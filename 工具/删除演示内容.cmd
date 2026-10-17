@echo off
chcp 936 >nul
setlocal
set ROOT=%~dp0..
echo.
echo 正在删除演示内容：
echo   - 0A客户端框架演示\ 目录（演示客户端源码与资源）
echo   - 本地化文本\表格\演示.csv（演示词条表）
echo   - 资源\示例图\（演示用示例图）
echo 框架本体不受影响；下次构建会自动重导本地化文本生成物。
echo.
if exist "%ROOT%\0A客户端框架演示" (
    rd /s /q "%ROOT%\0A客户端框架演示"
) else (
    echo 提示：未找到「0A客户端框架演示」目录（可能已删除），继续清理其余演示残留。
)
if exist "%ROOT%\本地化文本\表格\演示.csv" del /q "%ROOT%\本地化文本\表格\演示.csv"
if exist "%ROOT%\本地化文本\数据类\本地化文本库.cs" del /q "%ROOT%\本地化文本\数据类\本地化文本库.cs"
if exist "%ROOT%\本地化文本\数据类\本地化键.cs" del /q "%ROOT%\本地化文本\数据类\本地化键.cs"
if exist "%ROOT%\资源\示例图" rd /s /q "%ROOT%\资源\示例图"
echo.
echo 已清理演示内容；下次构建会自动重导（生成物重新出现，但不含演示词条）。
echo 如需恢复：git restore 0A客户端框架演示 资源/示例图 "本地化文本/表格/演示.csv"
echo.
pause
