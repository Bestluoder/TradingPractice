@echo off
setlocal
cd /d "%~dp0"
if errorlevel 1 goto directory_fail

set "MSBUILD_EXE=%ProgramFiles(x86)%\Microsoft Visual Studio\2019\Professional\MSBuild\Current\Bin\MSBuild.exe"
set "VSTEST_EXE=%ProgramFiles(x86)%\Microsoft Visual Studio\2019\Professional\Common7\IDE\CommonExtensions\Microsoft\TestWindow\vstest.console.exe"
set "TEST_DLL=TradingPractice.Tests\bin\AnyCPU\Debug\TradingPractice.Tests.dll"
set "TEST_ADAPTER=packages\MSTest.TestAdapter.2.1.2\build\_common"
set MSBUILDDISABLENODEREUSE=1

for %%F in ("%MSBUILD_EXE%" "%VSTEST_EXE%" "TradingPractice.sln" "%TEST_ADAPTER%\Microsoft.VisualStudio.TestPlatform.MSTest.TestAdapter.dll") do (
    if not exist "%%~F" (
        echo ERROR: Missing "%%~F"
        goto prerequisite_fail
    )
)

echo BUILD START
"%MSBUILD_EXE%" TradingPractice.sln /t:Build /p:Configuration=Debug "/p:Platform=Any CPU" /m:1 /nr:false /p:UseSharedCompilation=false
set "VERIFY_EXIT=%ERRORLEVEL%"
if not "%VERIFY_EXIT%"=="0" goto build_fail
echo BUILD PASS

rem The build produces the test DLL; check it before starting tests.
if not exist "%TEST_DLL%" (
    echo ERROR: Missing "%TEST_DLL%"
    set "VERIFY_EXIT=1"
    goto test_fail
)

echo TEST START
"%VSTEST_EXE%" "%TEST_DLL%" /TestAdapterPath:"%TEST_ADAPTER%"
set "VERIFY_EXIT=%ERRORLEVEL%"
if not "%VERIFY_EXIT%"=="0" goto test_fail
echo TEST PASS
echo FINAL PASS
exit /b %VERIFY_EXIT%

:directory_fail
echo ERROR: Cannot enter the project directory.
:prerequisite_fail
set "VERIFY_EXIT=1"
:build_fail
echo BUILD FAIL ^(exit=%VERIFY_EXIT%^)
echo TEST SKIPPED
goto final_fail

:test_fail
echo TEST FAIL ^(exit=%VERIFY_EXIT%^)
:final_fail
echo FINAL FAIL ^(exit=%VERIFY_EXIT%^)
exit /b %VERIFY_EXIT%
