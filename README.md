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
