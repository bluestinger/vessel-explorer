"""Local macOS test/build launcher for one named development AVD only."""
import argparse
from collections import Counter
from datetime import datetime
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
import sys
import time
import xml.etree.ElementTree as ET
from zipfile import ZipFile

ROOT = Path(__file__).resolve().parents[1]
AVD = 'Pico_Emulator_6_3'
APP = 'com.vesselxplorer.demo'
OTHER = 'com.DefaultCompany.SpatialOdyssey'
APK = ROOT / 'Builds/Android/VesselExplorer.apk'
RELEASE = ROOT / 'Builds/Android/VesselExplorer-V1.0.0-PICO.apk'
RECEIPT = ROOT.parent / 'artifacts/VesselRelease/V1.0.0/校验通过.json'
CONTROLLER = ROOT / 'Tools/controller.py'

def require(condition, reason):
    if not condition:
        raise SystemExit(reason)

def capture(*cmd, timeout=40):
    r = subprocess.run(cmd, text=True, capture_output=True, errors='replace', timeout=timeout)
    require(r.returncode == 0, (r.stderr or r.stdout or '操作失败')[-900:])
    return r.stdout.strip()

def emulator(*command):
    result = json.loads(capture('pico-cli','emulator',*command,'--format','json',timeout=300))
    require(result.get('tool_status') in ('SUCCESS','PARTIAL'), 'PICO 模拟器操作失败。')
    return result['data']

def check_online(device):
    state = emulator('status','--adb-device',device)
    require(state.get('adbOnline') is True and state.get('adbDeviceId',device)==device,
            '模拟器未在线，已停止。')
    name = capture('adb','-s',device,'emu','avd','name').splitlines()
    require(name and name[0].strip()==AVD,'目标设备名称不匹配，未继续操作。')

def shell(device,*command):
    check_online(device)
    return capture('pico-cli','shell','--device',device,'--',*command)

def connect(start=True):
    state=emulator('status')
    if not start:
        require(state.get('adbOnline'), '请先启动 Pico_Emulator_6_3 并进入《血管探险》，再检查手柄。')
    if not state.get('adbOnline') and not state.get('processRunning'):
        avds=emulator('list')['avds']
        require(any(x.get('name')==AVD for x in avds), '未找到 '+AVD)
        print('正在启动',AVD)
        state=emulator('start','--avd',AVD)
    device=state.get('adbDeviceId')
    require(device and re.fullmatch('emulator-[0-9]+',device),'未定位到模拟器。')
    for _ in range(50):
        if emulator('status','--adb-device',device).get('adbOnline'):
            if shell(device,'getprop','sys.boot_completed')=='1':
                print('已确认',AVD,device)
                return device
        time.sleep(2)
    raise SystemExit('模拟器尚未完成启动。')

def set_odyssey(device,hide):
    # Refuse system apps, other users, other packages and other AVDs.
    def listed(flag):
        listing=shell(device,'pm','list','packages','-3',flag,'--user','0',OTHER)
        require(not any(x in listing for x in ['Error:', 'Exception', 'Unknown option']), '无法读取应用列表。')
        return 'package:'+OTHER in listing.splitlines()
    if listed('-d' if hide else '-e'):
        print('SpatialOdyssey 已处于目标状态。')
        return
    require(listed('-e' if hide else '-d'),'未找到可处理的 SpatialOdyssey，未修改其他应用。')
    result=shell(device,'pm','disable-user' if hide else 'enable','--user','0',OTHER)
    require(listed('-d' if hide else '-e'), '状态未确认。'+result[-200:])
    print('已停用 SpatialOdyssey，保留应用数据。' if hide else '已恢复 SpatialOdyssey。')

def validate_tests(result):
    cases=ET.parse(result).findall('.//test-case')
    passed={case.get('name') for case in cases if case.get('result')=='Passed'}
    required={'OpeningMusic_CrossfadesToSingleVesselLoop_AndBack',
              'EmulatorNavigation_StepsInFourDirectionsAndRecallsHiddenPanels',
              'InfoBubble_FitsWrappedTextAndShrinksWithoutRelatedItems',
              'VesselSamples_AdvanceInOrder_AndRestoreCurrentQuest',
              'VesselBounds_ContainSamplesPanelsAndBloodFlow_AfterNarrowing',
              'VesselReset_RestoresRigHandsAndWindows_PreservesProgress',
              'EmulatorControllers_GripAndRayStayTogether_ValidPoseRestored',
              'VesselPages_OnlyOneVisible_ExerciseAcceptsDrag',
              'VesselReport_GraphOpensBesideResultsOnlyOnPress'}
    require(required <= passed and len(passed)==len(cases),
            '场景测试未通过或结果不完整，请查看 '+str(result))
    print('已通过',len(cases),'项场景测试。')

def unity_error(log):
    if not log.is_file():
        return 'Unity 未生成日志，请检查编辑器能否正常启动。'
    lines = log.read_text(errors='replace').splitlines()
    for i, line in enumerate(lines):
        if line.startswith('UnityException: Error') and i + 1 < len(lines):
            return lines[i + 1].strip()[:600]
        if line.startswith('* What went wrong:'):
            return '\n'.join(lines[i + 1:i + 5])[:600]
        if any(marker in line for marker in ('Licensing initialization failed', 'error CS',
                                             'BuildFailedException:', 'InvalidDataException:')):
            return line.strip()[:600]
    return '请检查本次日志中的首个构建错误。'

def build():
    version = (ROOT/'ProjectSettings/ProjectVersion.txt').read_text().splitlines()[0].split()[-1]
    editor=Path('/Applications/Unity/Hub/Editor')/version/'Unity.app/Contents/MacOS/Unity'
    require(editor.is_file(), '找不到 Unity '+version)
    require(not (ROOT/'Temp/UnityLockfile').exists(),'请先关闭这个工作区副本的 Unity 编辑器。')
    sdk=json.loads((ROOT/'Packages/manifest.json').read_text())['dependencies']['com.unity.xr.picoxr']
    require(sdk.startswith('file:') and (ROOT/'Packages'/sdk[5:]/'package.json').is_file(), '未找到本机 PICO Unity SDK。')
    logs=ROOT/'Logs'/datetime.now().strftime('%Y%m%d-%H%M%S-%f')
    logs.mkdir(parents=True)
    print('本次日志',logs)
    def unity(stage,*args):
        log=logs/(stage+'.log')
        result=subprocess.run([str(editor),'-batchmode','-projectPath',str(ROOT),'-buildTarget','Android',
                               '-logFile',str(log),*args], cwd=ROOT)
        if result.returncode != 0 or not log.is_file():
            raise SystemExit('Unity 运行失败。' + unity_error(log) + '\n日志 ' + str(log))
        return log
    print('正在运行场景测试，首次导入需要一些时间。')
    results=logs/'play.xml'
    unity('tests','-runTests','-testPlatform','PlayMode','-testFilter',
          'VesselExplorer.Tests.SceneStructurePlayModeTests','-testResults',str(results))
    validate_tests(results)
    print('正在构建血管探险。')
    log=unity('build','-quit','-executeMethod','VesselExplorer.EditorTools.Phase6Runner.BuildAndExit')
    require('[Phase6] Android build Succeeded' in log.read_text(errors='replace') and APK.is_file(),
            '未确认本次构建成功。')
    aapt=editor.parents[1]/'PlaybackEngines/AndroidPlayer/SDK/build-tools/36.0.0/aapt'
    if not aapt.is_file():
        aapt=Path.home()/'Library/Android/sdk/build-tools/36.0.0/aapt'
    info=capture(str(aapt),'dump','badging',str(APK))
    require("package: name='"+APP+"'" in info and "application-label:'血管探险'" in info,
            'APK 包名或应用名称不匹配，已停止。')
    with ZipFile(APK) as z:
        require(z.testzip() is None, 'APK 完整性检查失败。')
        meta=next((z.read(n) for n in z.namelist() if n.endswith('/global-metadata.dat')),b'')
        require(all(x in meta for x in (b'OpeningMusic', b'ResetGrips', b'RestoreWindows', b'EmulatorControllerView',
                                        b'AnchorPanelTop', b'ConstrainObjects', b'ClampSphere', b'EmulatorVesselNavigation')),
                'APK 缺少新版代码。')
        require(any(b'ResetButton' in z.read(n) for n in z.namelist() if re.fullmatch('assets/bin/Data/level[0-9]+',n)),
                '没有找到复位按钮。')

def release_digest():
    require(RELEASE.is_file() and RECEIPT.is_file(), '缺少已校验的 V1.0.0 安装包或构建记录。')
    record=json.loads(RECEIPT.read_text())
    require(record.get('completed') is True and record.get('package')==APP and
            record.get('version')=='V1.0.0', '构建记录和目标版本不一致。')
    h=hashlib.sha256()
    with RELEASE.open('rb') as stream:
        for chunk in iter(lambda:stream.read(1024*1024),b''):
            h.update(chunk)
    require(h.hexdigest()==record.get('apk_sha256'), '安装包已变化，未安装。')
    return h.hexdigest()

def installed_digest(device):
    paths=shell(device,'pm','path',APP)
    base=[line[8:] for line in paths.splitlines() if line.startswith('package:/') and line.endswith('/base.apk')]
    require(len(base)==1, '未找到唯一的《血管探险》安装包。')
    digest=shell(device,'sha256sum',base[0]).split()
    require(digest and re.fullmatch(r'[0-9a-f]{64}',digest[0]), '无法核对已安装的版本。')
    return digest[0]

def enable_controller(device, left=False):
    check_online(device)
    side='左' if left else '右'
    if CONTROLLER.is_file():
        p=subprocess.run([sys.executable,'-B',str(CONTROLLER),'--left' if left else '--right'],capture_output=True,
                         text=True,timeout=75)
        if p.returncode==0:
            if '手柄按键 False' in p.stdout:
                print('检测到手柄按键模式关闭，已重新开启。')
            print(f'已确认{side}手柄在线、手柄按键模式开启。')
            return True
    print(f'未能自动确认按键模式。请在底部选择{side}手柄，左侧手柄图标提示 Enable Controller Button Mode 时点一次。')
    return False

def launch(device, apk=APK, expected=None):
    installed='package:'+APP in shell(device,'pm','list','packages',APP).splitlines()
    if installed:
        check_online(device)
        subprocess.run(['pico-cli','app','stop',APP,'--device',device],check=True,timeout=60)
    if not (installed and expected and installed_digest(device)==expected):
        check_online(device)
        flags=['--replace'] if installed else []
        subprocess.run(['pico-cli','app','install',str(apk),*flags,'--device',device],check=True,timeout=240)
    require('package:' in shell(device,'pm','path',APP),'未确认安装。')
    if expected:
        require(installed_digest(device)==expected, '设备上的安装包与 V1.0.0 不一致，未启动。')
        print('已核对模拟器中的 V1.0.0 安装包。')
    enable_controller(device)
    result=shell(device,'am','start','-W','-a','android.intent.action.MAIN',
                 '-c','android.intent.category.LAUNCHER','-n',APP+'/com.unity3d.player.UnityPlayerActivity',
                 '--ez','vessel.emulatorControllers','true')
    require('Status: ok' in result and 'Error:' not in result, '应用未能启动。'+result[-400:])
    time.sleep(3)
    require(shell(device,'pidof',APP).strip(),'进程已退出，请查看模拟器日志。')
    print('血管探险已启动。点回模拟器画面，按任意键进实验室。瞄准红圈再按 U。')
    print('进入血管后，用 U 点「场景控制」和「正常 / 病变」，再用字母 O 选内壁斑块。')
    if apk == APK:
        print('左下角「移动与面板」可直接移动和开关窗体。右手 I/K/J/L，左手 W/S/A/D。')

def input_log(device):
    check_online(device)
    raw=capture('pico-cli','app','logcat','--package',APP,'--device',device,
                '--lines','400','--tag','Unity','--level','I','--out-format','threadtime')
    return [line for line in raw.splitlines()
            if re.search(r'\[(VesselTabs|VesselNav|HandView|Hotkeys|Medical|Quest|LabCube|LabPortal)\]',line)]

def summarize(before, after):
    # Compare timestamped records for the same PID, without clearing device logs.
    old=Counter(before)
    events=[]
    for line in after:
        if old[line]:
            old[line]-=1
            continue
        m=re.search(r'\[VesselTabs\] (right|left) trigger=(True|False) grip=(True|False) hit=([\w.-]+)',line)
        if m:
            side='左手' if m[1]=='left' else '右手'
            press='扳机' if m[2]=='True' else '握把'
            events.append(side+press+'已收到，射线命中 '+m[4])
        for pattern,label in ((r'\[VesselTabs\] selected=(\w+)','已选择标签'),
                              (r'\[VesselNav\] (.+)','移动输入'),
                              (r'\[Hotkeys\] (.+)','切换面板'),
                              (r'\[HandView\] Left .*?active=(True|False)','左手交互节点启用'),
                              (r"\[Medical\] selected: '(\w+)'",'已选中实体'),
                              (r'\[Quest\] completed: (\w+)','任务完成'),
                              (r'\[HandView\] Right .*?active=(True|False)','右手交互节点启用'),
                              (r'\[LabCube\] side=R hover=(True|False)','右手按下时瞄准方块')):
            match=re.search(pattern,line)
            if match:
                events.append(label+' '+match[1])
    return events

def diagnose(device, left=False):
    require('package:'+APP in shell(device,'pm','list','packages',APP).splitlines(),
            '没有安装《血管探险》。请运行「启动血管探险.command」。')
    installed=installed_digest(device)
    if APK.is_file() and hashlib.sha256(APK.read_bytes()).hexdigest()==installed:
        with ZipFile(APK) as z:
            meta=next((z.read(n) for n in z.namelist() if n.endswith('/global-metadata.dat')),b'')
        if b'EmulatorVesselNavigation' in meta:
            print('已核对模拟器安装了含「移动与面板」的本地测试包。')
        else:
            print('当前测试包还没有「移动与面板」，请用 ./启动血管探险.command 重建。')
    elif RECEIPT.is_file() and installed==json.loads(RECEIPT.read_text()).get('apk_sha256'):
        print('已安装旧版 V1.0.0 发布包。验证「移动与面板」请用 ./启动血管探险.command 重建。')
    else:
        print('已安装的版本与本地测试包不一致。')
    enable_controller(device, left)
    pid=shell(device,'pidof',APP)
    require(pid, '请先打开《血管探险》。')
    before=input_log(device)
    side,forward,back,toggle,trigger=('左','W','S','X','Q') if left else ('右','I','K','空格','U')
    print(f'请点回模拟器，松开抓取。{side}手按 {forward} 前进、{back} 后退，按两次 {toggle}，再用 {trigger} 点「移动与面板」和「前进」。')
    input('测试结束后回到这个终端，按回车读取本次结果。')
    require(shell(device,'pidof',APP)==pid,'应用已重启，请在同一次运行中测试。')
    events=summarize(before,input_log(device))
    for event in events[-25:]:
        print(event)
    if not events:
        print(f'没读到本次按键或选择记录。确认焦点在画面、{side}手射线可用，并先松开抓取。')
    elif any('射线命中 '+name in e for e in events for name in ('none','Background')):
        print('有按键未落在目标上。请停在标签文字中央，松开所有键后再点。')
    folder=ROOT/'Logs'
    folder.mkdir(exist_ok=True)
    (folder/'手柄检查.txt').write_text('\n'.join(events) + '\n' if events else '没有本次交互记录\n')

def main():
    parser=argparse.ArgumentParser()
    action=parser.add_mutually_exclusive_group()
    action.add_argument('--hide-odyssey',action='store_true')
    action.add_argument('--restore-odyssey',action='store_true')
    action.add_argument('--install-verified',action='store_true')
    action.add_argument('--check-keys',action='store_true')
    action.add_argument('--build-only',action='store_true')
    parser.add_argument('--left',action='store_true',help='仅配合 --check-keys 检查左手柄')
    args=parser.parse_args()
    if args.left and not args.check_keys:
        parser.error('--left 需要同时指定 --check-keys')
    if args.build_only:
        build()
        print('已验证本次测试包，未操作设备。', APK)
        return
    require(shutil.which('pico-cli') and shutil.which('adb'),'未找到 pico-cli 或 adb。')
    if args.check_keys:
        diagnose(connect(start=False), args.left)
    elif args.install_verified:
        digest=release_digest()
        launch(connect(),RELEASE,digest)
    elif args.hide_odyssey or args.restore_odyssey:
        set_odyssey(connect(),args.hide_odyssey)
    else:
        build()
        launch(connect())

if __name__=='__main__':
    try:
        main()
    except (OSError, ValueError, EOFError, subprocess.SubprocessError, ET.ParseError) as exc:
        sys.exit('已停止。'+str(exc))
