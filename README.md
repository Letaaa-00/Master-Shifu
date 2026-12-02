# DigitalTwin · DigiPhant

Unity 6000.6.10f1（URP 17.6.0）。打开 `Assets/DigiPhant/Scenes/DigiPhant.unity`。
运行、校准、录制和验证记录见 [DIGIPHANT_SETUP.md](DIGIPHANT_SETUP.md)。

## 从干净检出恢复资源

在项目根目录运行以下命令。使用 Apple Silicon Mac 上的 Python 3.13 或兼容版本。
这些命令面向干净检出，若本地已有资源，先检查差异并保留本地修改。

```sh
git clone https://github.com/kommanderpi/studentstarter.git DigiPhantStarter
git -C DigiPhantStarter checkout --detach 4e6dab5271c618d1c0bfb2022c41c0d37cd8d69f
cp -R DigiPhantStarter/Elephant Assets/Elephant
cp DigiPhantStarter/Elephant.meta Assets/Elephant.meta
python3 -m venv DigiPhantStarter/Tracking/.venv
DigiPhantStarter/Tracking/.venv/bin/python -m pip install -r DigiPhantStarter/Tracking/requirements.txt
```

姿态模型随 starter 位于 `DigiPhantStarter/Tracking/pose_landmarker_full.task`。
然后在 Unity 中打开项目和上述场景。场景、DigiPhant 脚本和元数据已纳入本仓库。
团队版演出视频验收并上传 Drive 后，将观看链接添加到此处。

## MediaPipe 手势驾驶

在项目根目录运行一次，下载 Google 的 Gesture Recognizer 模型：

```sh
curl -fL https://storage.googleapis.com/mediapipe-models/gesture_recognizer/gesture_recognizer/float16/1/gesture_recognizer.task -o DigiPhantStarter/Tracking/gesture_recognizer.task
```

打开 DigiPhant 场景，按 **Play**，选人数、追踪模式和 **Camera**，
勾选 **P1 right-hand driving**。手势驾驶在识别到 P1 后即可使用。身体骨骼控制与录制仍需设定 10 秒中立姿势。单人试玩可选 **1 → Seated / upper body**。
单人驾驶时，右手保持在画面内，正对镜头。三人模式的动作分工见下文。

| P1 右手 | 大象 |
| --- | --- |
| 张掌 | 前行，播放走路动画 |
| 握拳 | 后退，播放倒退动画 |
| 张掌或握拳，同时向自己的左边或右边转头 | 按转头幅度向同一侧转向 |
| 只伸食指朝上 | 跳一次。手势释放后可再跳 |
| 只伸食指朝下 | 播放 `lay` 下蹲，松开回到站姿 |
| 右手比 V（食指和中指伸开） | 左前脚向前踢一次，松开后可再踢 |
| 其它手势或手离开画面 | 停止移动 |

头朝正前方时沿直线行进。方向以 P1 自己的左右为准。转向由鼻尖相对双眼的位置估计，脸部关键点不可见时回到直行。
跳跃使用运行时抛物线和已有的跑步姿态，前进中起跳可保留起跳时的前进速度。
取消勾选可恢复原来的身体驾驶。若刚下载完模型，重新进入 Play 或点击预览的 **Retry**。

Unity 编辑器自动运行本仓库的 `Tracking/bridge.py`，继续使用 starter 的环境和姿态模型。
Gesture Recognizer 复用同一张相机帧，使用姿态追踪的 P1 右腕定位驾驶者。
官方模型 SHA-256 为 `97952348cf6a6a4915c2ea1496b4b37ebabc50cbbf80571435643c455f2b0482`。

## 功夫练武场

`Assets/StudentWork/Scenes/DigiPhant_KungFu.unity` 是 DigiPhant 场景的副本，换上了功夫主题的练武场：
石板广场、大殿、双塔、木人桩和梅花桩等器械，以及云海里的群山。操作方式不变，原场景没有改动。

| 晨光翠色 | 赤霞黄昏 |
| --- | --- |
| ![Jade Morning](Docs/kungfu-jade-morning.jpg) | ![Crimson Dusk](Docs/kungfu-crimson-dusk.jpg) |

用菜单 **DigiPhant > Kung Fu** 切换两套配色、切换机位或重新生成。
说明见 [Assets/StudentWork/KungFuDojo/README.md](Assets/StudentWork/KungFuDojo/README.md)。

### 初级山门试炼

恢复上文的 Elephant 资源、Python 环境及手势模型后，在 Unity 6000.6.10f1 打开
`Assets/StudentWork/Scenes/DigiPhant_KungFu.unity` 并按 **Play**。
场景默认使用三人全身摄像头、三人动作驾驶和后上方跟随镜头。
P1 转头控制方向。P2 举左手前进、举右手后退。P3 双手举起触发跳跃，任一腿踢出触发踢击。
请让 P3 的双脚都留在画面内。

1. **木人桩**：沿七个依次点亮的路标绕过五根木人桩。到跳台前，P3 举起双手跳到木台上。
   放下双手后再举一次，跳回地面。
2. **浪子踢球**：沿金色光带抵达下一道光圈，依次面对三个巨型蒙面木偶和一颗巨型练功球。
   P3 踢腿击退当前目标，清除四个目标后完成试炼。

**Return to starting position** 会重置大象和两关进度。
