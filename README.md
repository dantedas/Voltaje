# Voltaje

Juego de disparos y parkour hecho en Unity 6000.3.31f1. Se juega contra bots o con amigos en la misma red, en PC con Windows y en Android.

## Modos

Duelo 1v1, Parejas 2v2, Tríos 3v3, Caos, Asesino y Zona PvP.

## Abrirlo en Unity

1. Descarga o clona este proyecto.
2. Ábrelo con Unity 6000.3.31f1.
3. Abre la escena `Assets/Scenes/Voltaje.unity` y dale a Play.

## Controles en PC

| Tecla | Qué hace |
|---|---|
| W A S D | Correr |
| Espacio | Saltar, doble salto y pasar vallas |
| Correr hacia un muro | Trepar, subir al borde o correr por él |
| Shift | Impulso |
| Ctrl o C | Deslizarse |
| Clic izquierdo / derecho | Disparar / apuntar |
| 1 2 3 4, rueda o Q | Cambiar de arma |
| R | Recargar |
| F, G, E, H | Golpe, utilidad, voltereta, agarrar |
| X, Z | Vendarse, jeringa |
| V | Primera o tercera persona |
| T, M, N | Chat, micrófono, callar a los bots |

## La IA de los bots

Los bots funcionan sin nada más. Para conversar con ellos con voz hace falta una carpeta `IA` junto al juego, con llama.cpp, whisper.cpp, Piper y sus modelos. No está aquí porque pesa más de 2 GB. Todo corre en tu computador.