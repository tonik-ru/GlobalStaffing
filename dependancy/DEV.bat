@echo off
cd D:\Projects\GlobalStaffing\GlobalStaffing\ui
CHOICE /C YN /T 10 /D N /M "Do you want run install?"
if %ERRORLEVEL% EQU 2 goto end
CMD /C npm install
ECHO Ready to build
PAUSE
:end
CMD /C npm run dev
PAUSE
:end
CMD explorer http://localhost:5555
exit