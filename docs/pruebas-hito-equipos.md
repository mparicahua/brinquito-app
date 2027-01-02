# Pruebas a mano del hito E (elegir equipo y compartir localhost)

Lo que solo se puede probar con los equipos de verdad. Paso a paso en [probar-hito-equipos.md](probar-hito-equipos.md).
Resultado: ✅ pasa, ❌ falla (con nota), ➖ no aplica. Vacío = no se anotó por separado.

## PE1. Equipos

| # | Prueba | Requisito | POCO + tablet |
|---|--------|-----------|---------------|
| PE1.1 | Los dos equipos salen en **Equipos** con su nombre; la entrada fantasma no sale | RF-E1 | |
| PE1.2 | Elegir el otro equipo con un clic pasa el mouse y el teclado a ese equipo | RF-E2.1 | ✅ 2027-01-02 |
| PE1.3 | Brinquito recuerda el equipo al reabrirlo | RF-E2.3, RF-E2.4 | |
| PE1.4 | Si el recordado no está, usa el otro; al volver no quita el mouse | RF-E2.5 | |
| PE1.5 | Cada equipo guarda su borde de salto | RF-E3 | |
| PE1.6 | Tiempo del primer cambio a la tablet y de los siguientes | R-E3 | |

## PE2. Compartir localhost

| # | Prueba | Requisito | POCO + tablet |
|---|--------|-----------|---------------|
| PE2.1 | Un puerto compartido abre la página de la PC en los dos equipos como `localhost` | RF-E4.2 | ✅ 2027-01-02 |
| PE2.2 | Se repone solo al desconectar y reconectar el cable | RF-E4.4 | |
| PE2.3 | "nada escucha en la PC" cuando el servidor está apagado | RF-E4.7 | |
| PE2.4 | No pisa un `reverse` de otra herramienta y lo avisa | RF-E4.5 | |
| PE2.5 | Dejar de compartir y **Salir** quitan solo los reenvíos de Brinquito | RF-E4.3, RF-E4.6 | |
| PE2.6 | Servidor solo en IPv6 (`::1`): ¿carga en el equipo? | R-E2 | |

## PE3. Medición con dos equipos

| # | Prueba | Requisito | Resultado |
|---|--------|-----------|-----------|
| PE3.1 | **Ver medición** con dos equipos y varios puertos compartidos | RNF-E5 | |

Nota del 2027-01-02 (POCO F5 Pro y Galaxy Tab S10 FE conectados a la vez): Mharco probó el PR 12 y dijo que la
selección de equipo y los puertos de localhost funcionan "excelentemente" en los dos equipos. Las demás filas no se
anotaron por separado.
