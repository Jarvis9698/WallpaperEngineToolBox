@echo off
chcp 936 >nul
setlocal
set ROOT=%~dp0..
echo.
echo 运行框架测试（xUnit v3 + Avalonia.Headless）
echo   - 工程：工具\0A客户端框架测试\0A客户端框架测试.csproj
echo   - 覆盖：枚举转换器 / 本地设置 JSON 读写 / 语言显示名 / 视图定位器 / 可选文本块命中区域
echo.
dotnet test "%ROOT%\工具\0A客户端框架测试\0A客户端框架测试.csproj" --nologo %*
pause
