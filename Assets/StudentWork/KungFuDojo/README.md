# 功夫练武场（Kung Fu Training Ground）

DigiPhant 学习武术的场地：山顶上的石砌练武场，正面是两层大殿和两座塔，四周是云海和石灰岩山峰。
整套场景由 `Editor/` 里的脚本生成，全部是原创的低多边形模型，没有使用任何外部素材。

| 晨光翠色（Jade Morning） | 赤霞黄昏（Crimson Dusk） |
| --- | --- |
| ![Jade Morning](../../../Docs/kungfu-jade-morning.jpg) | ![Crimson Dusk](../../../Docs/kungfu-crimson-dusk.jpg) |

## 怎么用

1. 打开 `Assets/StudentWork/Scenes/DigiPhant_KungFu.unity`，按 **Play**。
2. 操作方式和原来的 DigiPhant 场景完全一样（人数、Camera、中立姿势、手势驾驶、录制）。

这个场景是 `Assets/DigiPhant/Scenes/DigiPhant.unity` 的副本，原场景没有改动。

## 菜单：DigiPhant > Kung Fu

| 菜单项 | 作用 |
| --- | --- |
| **Build Kung Fu Scene (copy of DigiPhant scene)** | 重新生成全部资源，并更新 `DigiPhant_KungFu.unity` |
| **Inject Into Open Scene (saves a backup first)** | 把练武场放进当前打开的场景。会先存一份 `*_BeforeKungFu.unity` 备份 |
| **Mood > Jade Morning / Crimson Dusk** | 切换两套配色、天空、雾和灯光。模型不变 |
| **Camera > Low hero angle** | 低机位，几乎平视，大殿和山在大象身后（默认） |
| **Camera > Original reference angle** | 恢复 starter 原来的高机位俯视角度 |
| **Regenerate Assets** | 改了生成脚本之后，重新生成模型和材质 |

切换 Mood 或 Camera 之后记得保存场景（Cmd+S）。

## 场地里有什么

- **练武场**：半径 28 的圆形石板广场，中心是太极图，周围八块桩位石。
- **金色圆环**：半径约 15.8，标出大象能走到的最远位置（`DigiPhantLocomotion.stageRadius = 15`）。
- **大殿**：四米高的平台、十六级台阶和红毯，两层殿顶，两侧各一座三层塔。
- **练功器械**（`Training equipment` 组）：木人桩、梅花桩、兵器架、大鼓、铜锣、香炉、箭靶、沙袋。
- **背景**：牌楼、灯笼、旗幡、松树、桃花树、竹子、三圈远近不同的山峰、云海和祥云。

## 设计上的约束

- **只有布景**。没有碰撞体，也没有运行时脚本，不会影响大象的控制、追踪和录制。
- **高的东西都在金环外面**。大象和跟随相机能到的范围内没有任何高物体，所以不会穿模，也不会挡镜头。
- **器械可以挪**。`Training equipment` 下每件器械是独立物体，可以在场景里移动、旋转、复制或删除。
  想让大象绕桩、穿过器械，就把它们拖进金环里。它们没有碰撞体，大象会直接穿过去。
- **大殿方向跟着相机**。注入场景时，大殿会被放在相机正前方（大象身后）。

## 注入场景时改了什么

只改场景里的这几项，原来的大象、控制器、追踪设置都不动：

- 隐藏 `Stage` 和 `Stage distance grid (4 units)`（没有删除，取消隐藏即可恢复）。
- 主相机：背景改为 Skybox，远裁剪面 1500，视野 44°，位置改为低机位。
- `Key Light`：颜色、强度、方向按 Mood 设置。
- 场景的天空盒、雾和环境光。

## 文件

| 路径 | 内容 |
| --- | --- |
| `Editor/DojoMeshBuilder.cs` | 拼低多边形网格的工具（方块、圆柱、旋转体等） |
| `Editor/DojoShapes.cs` | 每一件东西的造型：屋顶、大殿、塔、器械、树、山、云 |
| `Editor/DojoPalette.cs` | 两套 Mood 的颜色、灯光，以及石板、瓦片、天空三张贴图的绘制 |
| `Editor/KungFuDojoBuilder.cs` | 摆放位置、生成资源和预制体、注入场景、菜单 |
| `Generated/` | 生成的网格、材质、贴图。不要手改，改脚本后用 **Regenerate Assets** |
| `Prefabs/KungFuTrainingGround.prefab` | 整个练武场的预制体 |

想改配色就改 `DojoPalette.cs` 里对应 Mood 的颜色；想改布局就改 `KungFuDojoBuilder.Generate` 里的坐标。
坐标以练武场中心为原点，**+Z 指向大殿**，单位是米（大象约 3 米高）。
