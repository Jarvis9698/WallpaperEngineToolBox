@echo off
chcp 936 >nul
setlocal
set ROOT=%~dp0..
echo.
echo 即将删除演示内容：
echo   - 0A客户端框架演示\ 目录（演示客户端与用例代码）
echo   - 本地化文本\表格\演示.csv（演示词条表）
echo   - 资源\示例图\（演示动图示例）
echo 主框架不受影响；下次构建会自动重新生成本地化文本库与本地化键。
echo.
if not exist "%ROOT%\0A客户端框架演示" (
    echo 未找到「0A客户端框架演示」目录，可能已经删除过。
    goto END
)
rd /s /q "%ROOT%\0A客户端框架演示"
if exist "%ROOT%\本地化文本\表格\演示.csv" del /q "%ROOT%\本地化文本\表格\演示.csv"
if exist "%ROOT%\本地化文本\数据类\本地化文本库.cs" del /q "%ROOT%\本地化文本\数据类\本地化文本库.cs"
if exist "%ROOT%\本地化文本\数据类\本地化键.cs" del /q "%ROOT%\本地化文本\数据类\本地化键.cs"
if exist "%ROOT%\资源\示例图" rd /s /q "%ROOT%\资源\示例图"
echo.
echo 已删除演示内容。下次构建将自动重新生成本地化文本库与本地化键（不含演示词条）。
echo 如需恢复：git restore 0A客户端框架演示 资源/示例图 "本地化文本/表格/演示.csv"
:END
echo.
pause
