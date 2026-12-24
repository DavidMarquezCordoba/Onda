# Onda 1.1.1

[Desarrollado por @davidcormavideo](https://www.instagram.com/davidcormavideo/)

Onda permite guardar el audio de un vídeo de YouTube y convertir archivos Opus locales a MP3. Guarda tu carpeta de destino y permite abrir el resultado desde la aplicación.

![Ventana principal de Onda para Windows](main.png)

## Instalación

Descarga y extrae el ZIP de tu equipo. Los paquetes incluyen una guía y no están firmados.

| Sistema | Paquete | Instalación |
| --- | --- | --- |
| Windows 10 y 11 x64 | [Windows](Onda-1.1.1-Windows.zip?raw=1) | Cierra Onda y abre Instalar-Onda.exe. |
| Mac con chip de Apple | [Apple Silicon](Onda-1.1.1-Apple-Silicon.zip?raw=1) | Abre Instalar-Onda.command. |
| Mac Intel de 64 bits | [Intel](Onda-1.1.1-Mac-Intel.zip?raw=1) | Abre Instalar-Onda.command. Requiere macOS 10.15 o posterior. |

En macOS, si ya tienes una copia, cierra Onda y mueve la aplicación anterior a la Papelera antes de instalar. Conserva la carpeta de preferencias. Las ediciones de Mac son experimentales.

## Uso

1. Elige la carpeta de destino y pega el enlace de un vídeo que tengas autorización para descargar.
2. Elige Automático para priorizar M4A y admitir Opus como alternativa. MP3 convierte el audio con pérdida.
3. Pulsa Descargar. Al finalizar puedes abrir la canción o localizarla en su carpeta.

La conversión local conserva el original. YouTube puede pedir verificación y bloquear una descarga. Onda no importa sesiones del navegador.

## Código y componentes

En Windows, ejecuta Compilar.ps1 con PowerShell desde una instalación de .NET Framework 4.8 con el compilador de C#. Usa Onda.cs, Main.xaml y Onda.ico. Los archivos .command incluyen el código de macOS y generan Onda.app mediante osacompile.

La primera utilización requiere conexión para obtener los componentes necesarios. Consulta los proyectos y sus licencias en [yt-dlp](https://github.com/yt-dlp/yt-dlp), [Deno](https://github.com/denoland/deno), [FFmpeg](https://ffmpeg.org/), [Gyan](https://github.com/GyanD/codexffmpeg) y [ffmpeg-static](https://github.com/eugeneware/ffmpeg-static).
