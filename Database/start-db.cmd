@echo off
REM Starts the LocalDB instance that holds StudySpaceDB.
REM LocalDB has no Windows service, so the instance is stopped whenever it has been idle.
REM Run this file (double-click) before pressing F5 if a page shows "Cannot create an automatic instance".
echo Starting LocalDB instance MSSQLLocalDB ...
sqllocaldb start MSSQLLocalDB
echo.
sqllocaldb info MSSQLLocalDB | findstr /C:"State" /C:"Instance pipe"
pause
