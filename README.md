# 🎙️ Voces que Transforman

Videojuego educativo en 3D, hecho en Unity 6, para estudiantes de Trabajo Social. El jugador asume el rol de un profesional que atiende cinco casos de intervención social, toma decisiones y recibe un informe final sobre su desempeño.

## Niveles

| Nivel | Caso | Área | Dificultad |
|---|---|---|---|
| 1 | Personas cuidadoras | Gestión pública y política social | Con pistas y retroalimentación inmediata |
| 2 | Elena y Joaquín | Salud · Personas mayores | Con pistas y retroalimentación inmediata |
| 3 | Marta y su familia | Víctimas · Desplazamiento forzado | Sin pistas; opciones más parecidas |
| 4 | Sara y Julián | Adolescentes · Salud sexual y reproductiva | Sin pistas; criterios al final del caso |
| 5 | Samuel | Niñez y adolescencia · Trabajo Social educativo | Sin pistas; todas las opciones parecen razonables |

> ⚠️ Algunos casos tratan temas sensibles (violencia contra personas mayores, desplazamiento forzado, embarazo adolescente, abuso sexual infantil y autolesiones). El juego avisa antes de cada caso y no muestra imágenes explícitas.

## Cómo funciona

- **La historia cambia según tus decisiones.** Cada opción tiene su propia respuesta y la escena siguiente depende de si elegiste bien, regular o mal.
- **Caminos alternativos:** si una decisión sale mal, aparecen situaciones nuevas, como recuperar la confianza de la persona.
- **Opciones parejas y en orden aleatorio**, para que no se adivine la respuesta.
- Al completar un nivel se desbloquea el siguiente.
- **Informe final:** resultado promedio y por nivel, ocho competencias, fortaleza, aspecto por mejorar y la retroalimentación de cada decisión (verde = la mejor, amarillo = regular, rojo = por revisar). Se puede guardar como archivo de texto.

## Controles

| Tecla | Acción |
|---|---|
| Ratón | Elegir opciones y botones |
| 1, 2, 3 | Elegir una opción |
| Espacio o Enter | Continuar |

**Para docentes:** en *Opciones → Todos los niveles abiertos (docentes) → Sí* se pueden probar todos los niveles sin jugarlos en orden.

## Abrir el proyecto en Unity

1. Instala **Unity Hub** y **Unity 6.6 (6000.6.11f1)**.
2. Descarga este repositorio: botón verde **Code → Download ZIP**.
3. Descomprímelo y en Unity Hub haz clic en **Add → Add project from disk**.
4. Abre la escena `Assets/Scenes/SampleScene` y presiona **Play**.

**Personajes:** los modelos y animaciones de Mixamo no están en el repositorio por su licencia. Sin ellos, el juego usa figuras simples. Para agregarlos, descárgalos de [mixamo.com](https://www.mixamo.com) y ponlos en `Assets/Resources/Personajes` y `Assets/Resources/Animaciones`.

## Scripts principales

| Archivo | Qué hace |
|---|---|
| `VocesGame.cs` | Script principal: menú, niveles, casos e informe final |
| `RoomBuilder.cs` | Construye la sala 3D y coloca a los personajes |
| `ModeloAnimado.cs` | Anima a los personajes de Mixamo |
| `AudioManager.cs` | Música, ambiente, efectos y voces |
| `Progreso.cs` | Guarda opciones y resultados |
| `UIFactory.cs` | Crea la interfaz |
| `CaseData.cs` | Estructura de los datos de los casos |
| `casos.json` | Textos de los cinco niveles |
