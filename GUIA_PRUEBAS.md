# Guía de pruebas

Para dos o tres personas que no hayan visto el juego. Una hora por persona, sin ayudarlas.

## Antes de empezar
1. En el menú principal, pulsar `F9`. Sale un aviso con la ruta del archivo donde se apunta todo (`pruebas_oru.csv`). Se queda en ese ordenador.
2. Decir solo esto: "Juega como quieras y ve diciendo en voz alta lo que piensas".

## Qué jugar
| Persona | Tramo | Qué se mira |
|---|---|---|
| 1 | Capítulos 1 y 2 | Si se entienden los controles sin leer las instrucciones y si La Lamprea se hace larga |
| 2 | Capítulos 3 y 4 | Si se entiende la luz, si saben trepar por la corteza blanda del tronco, y El Ermitaño y La Medusa Madre |
| 3 | Capítulos 5 a 7 | La Estatua, El Borrador y El Gusano |

Con el registro encendido, el botón JUGAR deja elegir cualquier capítulo.

## Qué apuntar a mano
- Dónde se paran más de un minuto sin saber qué hacer.
- Cuándo dicen que algo es injusto, y qué les dio.
- Si repetir el nivel entero al morir contra un jefe les hace dejarlo.
- Si ven la etiqueta NUEVA y abren INSTRUCCIONES al aprender una habilidad.
- Qué creen que ha pasado en cada escena muda. La importante es la del capítulo 4.

## Al terminar
En Unity, `Herramientas > Registro de pruebas > Resumen en la consola`. Por cada jefe salen los intentos, las victorias, el tiempo y los ataques que más vida quitan.

| Si pasa esto | Se cambia esto (prefab `Sala...` del jefe) |
|---|---|
| Más de 2 minutos y medio en vencerlo | Bajar `Vida Maxima` o subir `Maximo Por Descuido` |
| Más de 5 intentos | Mirar qué ataque quita más y alargar su aviso |
| Lo vencen a la primera sin perder vida | Subir `Vida Maxima` un 20 % |
