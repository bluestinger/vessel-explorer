"""Only the named PICO Emulator host. No APK changes or input gestures."""
import argparse,json,sys,subprocess,time
from pathlib import Path
HOME=Path.home()
CLIENT=HOME/'Library/PICO/sdk/6.3/emulator/skills/emulator-test-server-client/client.py'
def main():
    parser=argparse.ArgumentParser()
    target=parser.add_mutually_exclusive_group()
    target.add_argument('--right',action='store_true',help='使用模拟器右手柄，并开启按键模式')
    target.add_argument('--left',action='store_true',help='使用模拟器左手柄，并开启按键模式')
    args=parser.parse_args()
    hosts=json.loads((HOME/'.pico/cli/emulator-state.json').read_text())['states']
    match=[s for s in hosts if s.get('avd')=='Pico_Emulator_6_3' and s.get('processRunning') and s.get('testServerPort')]
    if len(match)!=1:sys.exit('未唯一识别运行中的 Pico_Emulator_6_3。')
    port=match[0]['testServerPort']
    if sum(x.get('testServerPort')==port and x.get('processRunning') for x in hosts)!=1:sys.exit('模拟器端口不唯一。')
    def call(*args):
        p=subprocess.run([sys.executable,'-B',str(CLIENT),'--port',str(port),'--timeout','4',*args],
                         text=True,capture_output=True,timeout=12)
        result=json.loads(p.stdout or p.stderr)
        if result.get('ok') is not True:sys.exit(str(result.get('error','无法读取模拟器状态。')))
        if args[0]!='state':print('模拟器命令',*args,'requestId',result.get('requestId'),'返回',result.get('data'))
        return result['data']
    def current():
        data=call('state')
        hand=data['interaction']
        print('Pico_Emulator_6_3',port,'跟踪',hand.get('trackingModeName'),'在线手',hand.get('onlineHand'),
              '手柄按键',hand.get('controllerKeyOpen'),'键盘输入',hand.get('keyboardInputOpen'))
        return data,hand
    data,hand=current()
    if not (args.right or args.left):return
    mode,side,label,keys=('controller_left',0,'左','Q 或 E') if args.left else ('controller_right',1,'右','U 或 O')
    def online():
        return hand.get('trackingModeName')=='controller' and hand.get('onlineHand') in (side,2)
    if not online() or hand.get('controllerKeyOpen') is not True:
        if not data.get('uiControlEnabled'):sys.exit(f'模拟器禁止自动操作。请手动选择{label}手柄并开启手柄按键模式。')
        if data.get('inputAction',{}).get('status') in ('pending','running','accepted'):sys.exit('已有模拟输入在执行，未修改。')
        if not online():
            call('mode',mode)
            time.sleep(.35)
            data,hand=current()
        if online() and hand.get('controllerKeyOpen') is False:
            call('call',json.dumps({'op':'invoke_cmd','cmd':'TOOL_CONTROLLER','extra':'On'}))
            time.sleep(.4)
            data,hand=current()
    if not online() or hand.get('controllerKeyOpen') is not True:
        sys.exit(f'请手动选{label}手柄，开启左侧手柄按键模式，再点击模拟器画面。')
    print(f'{label}手柄已在线，手柄按键模式已开启。点回模拟器画面后再按 {keys}。')
if __name__=='__main__':
    try:main()
    except (OSError,ValueError,KeyError,subprocess.SubprocessError) as e:sys.exit('读取模拟器状态失败。'+str(e))
