# 可能是原版特性拓展 · 工坊发布准备

工坊标题、简体中文和英文正文沿用《垃圾场拓展》的分语言方式。署名 Cycbloom，分类可选 `Mod`、`Gameplay`、`Simplified Chinese` 和 `English`。

| 发布字段 | 文件 |
| --- | --- |
| 中文标题和正文 | `title.zh-CN.txt`、`description.zh-CN.txt` |
| 英文标题和正文 | `title.en.txt`、`description.en.txt` |
| 简介备选 | `description-short.txt` |
| 条目封面 | `assets/preview.jpg` |
| 展示图 | `gallery/01-available-traits-page-1.png`、`gallery/02-available-traits-page-2.png`、`gallery/03-selected-trait-ranks.png` |
| 上传内容目录 | `release/TraitRanks/` |
| 手动安装包 | `release/TraitRanks-<版本号>.zip` |

三张展示图按顺序上传，依次为「可用特性」第一页、第二页，以及完整的「已选特性」界面。第三张包含底部的可用特性点数、特性数量和「继续」按钮。现有工坊条目编号为 3847418091，更新时沿用同一条目。[Steam 工坊](https://steamcommunity.com/sharedfiles/filedetails/?id=3847418091)。发布内容目录包含模组 DLL、清单、MIT 许可和 Localization 目录。

在 PowerShell 7 中运行 `./workshop/Prepare-Workshop.ps1` 可重新构建并准备上传目录。脚本会核验素材和模组清单，并在发布目录生成 SHA-256 清单。上传内容和更新工坊页面沿用条目编号 3847418091。

使用 `-UseCheckedBuild` 时，脚本会核对源码、检查脚本、游戏依赖和构建产物的哈希。文件变化或缺少检查记录时会重新构建。

## 心向革命军 II 答疑

开局革命军声望为 +30。第 8 天过后，已解锁「市场委托」且达到革命军的委托门槛后，每周四从原版革命军委托里额外抽一次。原版声望门槛为 20，实际发布仍遵守原版委托检查。池中包含奥克西莫注射器、废金属、安保钥匙卡和加工肉委托。若抽中的同一委托正在进行，会跳过重复发布。

原版特质的周一委托和原版周五的 80% 抽取继续生效。
