$ErrorActionPreference = "Stop"

$project = "src/SnakeWallpaper/SnakeWallpaper.csproj"
$output = "publish/win-x64"

dotnet restore $project
dotnet publish $project -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o $output

"Build complete: $output"
