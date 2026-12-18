"""Local macOS test/build launcher for one named development AVD only."""
import argparse
from datetime import datetime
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

def connect():
    state=emulator('status')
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
              'VesselReset_RestoresRigHandsAndWindows_PreservesProgress',
              'EmulatorControllers_GripAndRayStayTogether_ValidPoseRestored',
              'VesselPages_OnlyOneVisible_ExerciseAcceptsDrag',
              'VesselReport_GraphOpensBesideResultsOnlyOnPress'}
    require(required <= passed and len(passed)==len(cases),
            '场景测试未通过或结果不完整，请查看 '+str(result))
    print('已通过',len(cases),'项场景测试。')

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
        require(result.returncode==0 and log.is_file(),'Unity 运行失败，请查看 '+str(log))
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
        require(all(x in meta for x in (b'OpeningMusic', b'ResetGrips', b'RestoreWindows',b'EmulatorControllerView')),
                'APK 缺少新版代码。')
        require(any(b'ResetButton' in z.read(n) for n in z.namelist() if re.fullmatch('assets/bin/Data/level[0-9]+',n)),
                '没有找到复位按钮。')

def launch(device):
    check_online(device)
    subprocess.run(['pico-cli','app','install',str(APK),'--replace','--device',device],check=True,timeout=240)
    require('package:' in shell(device,'pm','path',APP),'未确认安装。')
    check_online(device)
    subprocess.run(['pico-cli','app','stop',APP,'--device',device],check=True,timeout=60)
    result=shell(device,'am','start','-W','-a','android.intent.action.MAIN',
                 '-c','android.intent.category.LAUNCHER','-n',APP+'/com.unity3d.player.UnityPlayerActivity',
                 '--ez','vessel.emulatorControllers','true')
    require('Status: ok' in result and 'Error:' not in result, '应用未能启动。'+result[-400:])
    time.sleep(3)
    require(shell(device,'pidof',APP).strip(),'进程已退出，请查看模拟器日志。')
    print('血管探险已启动。选右手柄并开启手柄按键模式，用 U 单击「设置 → 一键复位」。')

def main():
    parser=argparse.ArgumentParser()
    action=parser.add_mutually_exclusive_group()
    action.add_argument('--hide-odyssey',action='store_true')
    action.add_argument('--restore-odyssey',action='store_true')
    args=parser.parse_args()
    require(shutil.which('pico-cli') and shutil.which('adb'),'未找到 pico-cli 或 adb。')
    if args.hide_odyssey or args.restore_odyssey:
        set_odyssey(connect(),args.hide_odyssey)
    else:
        build()
        launch(connect())

if __name__=='__main__':
    try:
        main()
    except (OSError, ValueError, subprocess.SubprocessError, ET.ParseError) as exc:
        sys.exit('已停止。'+str(exc))
