# DigiPhant 本机配置与测试

## 环境与文件

- Apple Silicon Mac，macOS 26.6.2。Unity Personal，Unity 6000.6.10f1，URP 17.6.0。
- Python 3.13.2。环境位于 `DigiPhantStarter/Tracking/.venv`，使用原始依赖 MediaPipe 0.10.35 和 opencv-contrib-python 4.14.0.94。
- Starter 来源为 https://github.com/kommanderpi/studentstarter.git，使用提交 `4e6dab5271c618d1c0bfb2022c41c0d37cd8d69f`。克隆位于项目根目录，与 Assets 同级。
- 导入了 `Assets/Elephant` 和 `Assets/DigiPhant` 及原始元数据。运行现成的 DigiPhant 场景，保留项目原有 SampleScene 和 URP 设置。
- 对导入的 `Assets/DigiPhant/Editor/DigiPhantSetup.cs` 增加一行，使坐姿验证在 Camera 模式中执行。沿用原有运行时、录制脚本和 Python 依赖，无需额外插件。Savannah Course 为可选内容，本次使用参考舞台。
- 项目使用独立的本地 Git 仓库。恢复命令见 [README.md](README.md)。共享 Elephant 资源、starter、模型、虚拟环境、缓存和录制文件由 Git 忽略。

## 三人操作

1. 在 Unity 打开 `Assets/DigiPhant/Scenes/DigiPhant.unity`，按 Play。编辑器启动相机桥接，默认相机索引为 0。若预览停住，从系统的「隐私与安全性 → 相机」检查权限，再点 **Retry**。
2. 选人数 **3**，选择 **Full body** 或 **Seated / upper body**，然后点 **Camera**。全身模式需看见髋部和脚，坐姿模式需看见肩膀和双手。初次按未镜像预览从左到右分配编号。
3. 确认三人都取得编号，点击 **Set neutral pose (10 seconds)**，在舒适的中立姿势保持静止直到显示 **Neutral pose saved**。可选 **1** 先做单人调试。用 **Test sliders** 可独立测试骨骼。
4. P1 控制前腿，左手高度控制前进或后退，身体倾斜控制转向。P2 控制后腿，倾斜控制尾巴。P3 倾斜转动头部，右手高度卷动象鼻，双手间距控制耳朵。坐姿模式用抬手替代抬脚，用肩膀倾斜替代身体侧倾。
5. 遮挡或交叉后若编号错位，点 **Reassign people** 并重新校准。人数或追踪模式变化也需重新校准。**Return to starting position** 会回到起点并清除校准。停止 Play 会结束 Unity 启动的相机桥接。

## 数据与录制

OpenCV 从相机取帧，MediaPipe 在本机估计姿态。Python 把每个编号的六项信号和置信度发到本机 UDP 5055，同时把压缩预览发到 5057。Unity 通过 5056 向 Python 下发人数、模式与重置。Unity 用当前信号减去中立姿势基线，经置信度筛选和平滑后驱动骨骼和行走动画。默认置信度阈值为 0.5，追踪超时为 0.5 秒。

相机模式校准后，保持 Game 视图可见，点 **Record performance**。录完点 **Stop recording and save**，等 Saved。视频在 `Recordings/<session>/performance.mp4`，包含预览与大象，没有音频。播放检查每个人的动作和视频首尾，然后上传到团队 Drive，在 README 添加有访问权限的链接。导出失败时可根据 starter 的 `RECORDING.md` 用保留的帧重新编码。

## 本机验证

- 导入时核对了 124 项资源和模型校验和。Python `pip check` 通过，11 项测试通过，覆盖追踪、预览及 MP4 编码。
- Unity 编译及内置验证通过。覆盖骨骼、滑杆、坐姿、校准倒计时、模拟 UDP、追踪超时及步态。实际 Game 视图显示了走动的大象与 URP 材质。
- 相机索引 0 实机预览成功。单人坐姿模式收到实时 UDP 数据，Unity 报告 P1 已追踪。
- 用户选择和队友一起完成人体动作测试。三人编号、现场中立校准、实际动作验证、Game 视图录像及 Drive 上传留待该测试。自动编码测试已通过。
- 在独立的干净 Git 检出中按 README 恢复原始 Elephant 资源和 Python 环境。11 项 Python 测试及 Unity 的骨骼/追踪和步态两套验证再次通过。

## 手势驾驶扩展

另加 MediaPipe Gesture Recognizer，使用 P1 右手驾驶。设置、模型下载和手势表见 README。
桥接脚本在本仓库的 `Tracking/`，模型放在 starter 的 `Tracking/` 目录。
新增 3 项 Python 手势测试，原有 11 项 Python 测试通过，官方模型可运行 VIDEO 推理。
Unity 验证覆盖张掌转向、握拳倒退、单次起跳、落地、下蹲与追踪超时。真人手势联动仍需现场验证。

## 功夫练武场场景

- 新场景 `Assets/StudentWork/Scenes/DigiPhant_KungFu.unity` 由参考场景复制而来，加入预制体 `Assets/StudentWork/KungFuDojo/Prefabs/KungFuTrainingGround.prefab`。参考场景 `Assets/DigiPhant/Scenes/DigiPhant.unity` 及 `Assets/DigiPhant` 下的脚本没有改动。
- 练武场由 `Assets/StudentWork/KungFuDojo/Editor/` 的四个脚本生成，只有布景，没有碰撞体和运行时脚本。金色圆环对应 `stageRadius = 15`，高的物体都在大象和跟随相机的活动范围之外。
- 新场景里改动的设置：隐藏 `Stage` 与距离网格；主相机改为 Skybox 背景、远裁剪面 1500、视野 44°、低机位；`Key Light` 的颜色、强度和方向；天空盒、线性雾和三色环境光。菜单 **DigiPhant > Kung Fu > Camera > Original reference angle** 可恢复原机位。
- 两套配色 Jade Morning（默认）与 Crimson Dusk 用菜单 **DigiPhant > Kung Fu > Mood** 切换。
- 验证（2026-11-24，Apple Silicon Mac，Unity 6000.6.10f1 批处理模式）：脚本编译通过，资源与场景生成成功；用游戏相机和六个巡视机位渲染了两套配色的静帧并逐张检查，材质、阴影、天空方向正确。结果图在 `Docs/`。
- 尚未验证：新场景的 Play 模式、相机追踪下的实际行走、录制。这些需要在编辑器里由真人测试。
- 这台 Mac 上系统 Python 为 3.9.6，按 README 建立的 `DigiPhantStarter/Tracking/.venv` 可用：`pip check` 通过，starter 的 11 项和本仓库的 3 项 Python 测试通过。
