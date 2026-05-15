# Snake Wallpaper (Windows)

Wallpaper animado de cobrinha para Windows, leve e sem depender de Lively Wallpaper ou qualquer app externo.

## Recursos

- Funciona como wallpaper real no desktop
- Modo `AUTO` (movimento aleatorio)
- Modo `MANUAL` (WASD e setas)
- Recorde salvo localmente mesmo apos reiniciar o PC
- Aumento gradual de velocidade conforme come
- Passagem pelas bordas (sem morte na parede)
- Hotkeys globais
- Icone na bandeja para pausar/sair

## Atalhos

- `Ctrl + Alt + S`: alterna `AUTO`/`MANUAL`
- `Ctrl + Alt + P`: pausa/retoma
- `Ctrl + Alt + Q`: sair

No modo `MANUAL`, a cobrinha continua sob controle ate voce alternar de volta para `AUTO`.

## Rodar localmente

```powershell
dotnet run --project src/SnakeWallpaper/SnakeWallpaper.csproj
```

## Build para distribuicao

```powershell
./scripts/build.ps1
```

Saida: `publish/win-x64/`

## Configuracao

Edite `settings.json` ao lado do executavel:

- `Fps`
- `MaxFps`
- `FpsStepPerFood`
- `CellSize`
- `PauseWhenFullscreenApp`
- cores (`*ColorHex`)

Recorde: salvo em `%AppData%\SnakeWallpaper\save.json`.

## Iniciar com Windows

1. Pressione `Win + R`
2. Digite `shell:startup`
3. Crie um atalho para o `.exe` dentro dessa pasta

## Observacoes

- Projeto focado em baixo consumo de CPU e RAM
- Se outro app estiver em tela cheia e `PauseWhenFullscreenApp = true`, a animacao para temporariamente
