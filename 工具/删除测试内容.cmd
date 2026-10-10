@echo off
chcp 936 >nul
setlocal
set ROOT=%~dp0..
echo.
echo 即将删除测试内容（仓库自用件）：
echo   - 工具\0A客户端框架测试\ 目录
echo   - 工具\运行测试.cmd
echo.
echo 主工程不受影响：壁纸引擎工具箱.csproj 里的 InternalsVisibleTo 带 Exists 条件，目录删掉即自动失效；
echo 壁纸引擎工具箱.slnx 未登记测试工程，用户的构建本来就不含它。
echo.
if not exist "%ROOT%\工具\0A客户端框架测试" (
    echo 未找到"工具\0A客户端框架测试"目录，可能已经删除过。
    goto END
)
rd /s /q "%ROOT%\工具\0A客户端框架测试"
if exist "%ROOT%\工具\运行测试.cmd" del /q "%ROOT%\工具\运行测试.cmd"
echo.
echo 已删除。可用 git restore 工具/0A客户端框架测试 工具/运行测试.cmd 恢复；本脚本自身可手动删除。
:END
echo.
pause
