# AvatarStickerLimit

gogh（Focus with Your Avatar）mod：**单个自定义物品的贴纸上限 100 → 500**。

- `get_CanAddSticker` 恒 true（Harmony postfix）+ 界面「N / 100」改成「/ 500」
- 安装：`AvatarStickerLimit.dll` → `<gogh>\Mods\`（MelonLoader 0.7.x）
- 构建：`dotnet build -c Release -p:GameDir="<gogh 安装目录>"`

文件：`Core.cs` · `AvatarStickerLimit.csproj`
