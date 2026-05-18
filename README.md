# Snake Wallpaper (Windows)

Este é um projeto de um jogo da cobrinha (Snake) que funciona como um papel de parede interativo para Windows, leve e sem depender de Lively Wallpaper ou qualquer app externo.

## Como Obter o Jogo

Para baixar a versão executável do jogo, siga os passos abaixo:

1.  Vá para a seção de [Releases](https://github.com/minantiii/snake_wallpaper/releases) deste repositório no GitHub.
2.  Baixe o arquivo `.zip` da versão mais recente.
3.  Extraia o conteúdo do arquivo `.zip` em uma pasta de sua escolha.
4.  Execute `SnakeWallpaper.exe` para iniciar o jogo como papel de parede.

## Como Compilar o Projeto (para Desenvolvedores)

Se você deseja compilar o projeto a partir do código-fonte, siga estas instruções:

1.  **Pré-requisitos**: Certifique-se de ter o [.NET SDK (Windows Desktop)](https://dotnet.microsoft.com/download/dotnet/current) instalado em sua máquina.
2.  **Clonar o Repositório**:
    ```bash
    git clone https://github.com/minantiii/snake_wallpaper.git
    cd snake_wallpaper
    ```
3.  **Restaurar Dependências**:
    ```bash
    dotnet restore
    ```
4.  **Compilar o Projeto**:
    ```bash
    dotnet build
    ```
5.  **Publicar (Gerar Executável)**:
    ```bash
    dotnet publish -c Release -r win-x64 --self-contained true -o publish/win-x64
    ```
    Isso criará a pasta `publish/win-x64` com o executável e todas as dependências necessárias.
6.  **Executar**:
    Vá para a pasta `publish/win-x64` e execute `SnakeWallpaper.exe`.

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
