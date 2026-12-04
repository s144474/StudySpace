@echo off
echo Starting LocalDB instance MSSQLLocalDB ...
sqllocaldb start MSSQLLocalDB
echo.
sqllocaldb info MSSQLLocalDB | findstr /C:"State" /C:"Instance pipe"
pause
