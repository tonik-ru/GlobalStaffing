@echo off
cd D:\Projects\GlobalStaffing\GlobalStaffing\sveltekit
CHOICE /C YN /T 10 /D N /M "Do you want run install?"
if %ERRORLEVEL% EQU 2 goto end
CMD /C npm install
ECHO Ready to run dev mode of buildserver
PAUSE
:end
CMD /C npm run buildserver
PAUSE
exit