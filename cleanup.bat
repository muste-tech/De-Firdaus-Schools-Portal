@echo off
echo Cleaning up old files...
rmdir /s /q bin
rmdir /s /q obj
rmdir /s /q Migrations
del DeFirdausPortal.csproj.user 2>nul

echo Removing old NuGet packages...
dotnet clean

echo Restoring packages...
dotnet restore

echo Creating fresh migration...
dotnet ef migrations add InitialCreate

echo Dropping old database...
dotnet ef database drop --force

echo Creating fresh database...
dotnet ef database update

echo Done! Now run: dotnet run
pause
