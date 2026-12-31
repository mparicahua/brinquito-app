# Pruebas a mano del hito 1

Lista de lo que **solo se puede probar con los equipos de verdad**: la laptop Lenovo IdeaPad con Windows, el POCO F5
Pro y la Galaxy Tab S10 FE. Todo lo demás lo prueba el CI ([estrategia-de-pruebas.md](estrategia-de-pruebas.md)).

Paso a paso de P1 a P4: [probar-hito1.md](probar-hito1.md). Cómo usarla: en cada fase, se copia la tabla correspondiente al PR que la cierra y se llena. Resultado: ✅ pasa,
❌ falla (con nota), ➖ no aplica.

| Equipo | Android | Capa del fabricante |
|--------|---------|---------------------|
| POCO F5 Pro | 15 | HyperOS _por anotar_ |
| Galaxy Tab S10 FE | _por anotar_ | One UI _por anotar_ |
| Laptop Lenovo IdeaPad | Windows _por anotar_ | — |

## P0. Prueba rápida de UHID (T0.7)

Paso a paso en [prototipo-uhid.md](prototipo-uhid.md).

Probado el 2026-12-30 en el POCO F5 Pro; la tablet queda pendiente para cuando Mharco la tenga a mano.

| # | Prueba | POCO | Tablet |
|---|--------|------|--------|
| P0.1 | `PruebaUhid` abre `/dev/uhid` sin activar nada extra | ✅ vía `android.system.Os` | pendiente |
| P0.2 | Aparece el puntero nativo | ✅ flecha de mouse de Android | pendiente |
| P0.3 | Dibuja los círculos con suavidad | ✅ | pendiente |
| P0.4 | El puntero desaparece al terminar | ✅ (`UHID_CLOSE`) | pendiente |
| P0.5 | Tiempo por escritura (mediana / p95 / máximo) | 217 µs / 750 µs / 1856 µs | pendiente |
| P0.6 | ¿Hizo falta "Depuración USB (ajustes de seguridad)"? | ✅ No: funcionó con ese ajuste apagado | ➖ |

Salida del POCO: `UHID_START` al crear el mouse, `UHID_OPEN` (Android lo tomó) y `UHID_CLOSE` al quitarlo.

## Prueba del PR 5 en el POCO (2026-12-30)

Mharco probó Brinquito del PR 5 en la laptop con el POCO F5 Pro (Android 15): **el mouse pasa al celular y funciona**.
Lo que confirmó está en las tablas con ✅; lo que no se probó todavía queda en blanco.

## P1. Conexión (Fase 3)

| # | Prueba | POCO | Tablet |
|---|--------|------|--------|
| P1.1 | Al conectar, el icono pasa a "listo" en menos de 3 s (RF-1.4) | | |
| P1.2 | Con el aviso de depuración sin aceptar, la app dice qué hacer (RF-1.3) | | |
| P1.3 | Desconectar y reconectar el cable: vuelve a "listo" solo (RF-7.5, T3.5) | | |
| P1.4 | `adb shell ss -l` no muestra puertos de red abiertos por el agente (RNF-7) | | |

## P2. Salto, movimiento, clics y rueda (Fase 4)

| # | Prueba | POCO | Tablet |
|---|--------|------|--------|
| P2.1 | Empujar contra el borde derecho: el puntero pasa al equipo (RF-3.1) | ✅ | |
| P2.2 | Apuntar a la barra de desplazamiento de una ventana maximizada no hace saltar (RF-3.2) | | |
| P2.3 | Arrastrar una ventana contra el borde no hace saltar (RF-3.3) | | |
| P2.4 | En el equipo, el puntero se mueve suave y en la misma dirección (RF-4.1) | ✅ "más o menos fluido": ver P4 | |
| P2.5 | Con el mouse en el equipo, la PC no recibe clics ni rueda (RF-3.5) | | |
| P2.6 | Clic izquierdo abre una app; mantener y arrastrar mueve un icono (RF-5.1) | ✅ | |
| P2.7 | Clic derecho funciona como "Atrás" (RF-5.2) | ⚠️ Mharco lo sintió como otro clic, sin función propia; queda por revisar | |
| P2.8 | La rueda baja por una página en la misma dirección que en la PC (RF-5.3) | ✅ | |
| P2.9 | Con dos monitores, el borde entre ellos no hace saltar (RF-2.2) | ➖ si no hay | |

## P3. Volver y seguridad (Fase 5)

Estas son las más importantes: **nunca quedarse sin mouse**.

| # | Prueba | POCO | Tablet |
|---|--------|------|--------|
| P3.1 | `Ctrl` derecho trae el mouse de vuelta a la altura por donde salió (RF-6) | ✅ | |
| P3.2 | Desconectar el cable con el mouse en el equipo: vuelve a la PC en < 0,5 s (RF-7.1) | ✅ | |
| P3.3 | Bloquear la sesión (`Win+L`) con el mouse en el equipo: vuelve a la PC (RF-7.4) | ✅ | |
| P3.4 | `Ctrl+Alt+Supr` con el mouse en el equipo: vuelve a la PC (RF-7.4) | | |
| P3.5 | Matar Brinquito en el Administrador de tareas con el mouse en el equipo: el mouse de la PC funciona normal (RF-7.3) | | |
| P3.6 | Reiniciar el equipo con el mouse en él: vuelve a la PC (RF-7.1) | | |

## P4. Medición (T5.3)

| Medida | Meta | POCO | Tablet |
|--------|------|------|--------|
| Latencia mediana | ≤ 8 ms (RNF-1) | ✅ 1,5 ms (ida y vuelta 3,0 ms) | |
| Latencia p95 | ≤ 16 ms (RNF-1) | ✅ 3 ms (ida y vuelta 6,0 ms; máximo 16,2 ms) | |
| Mayor hueco entre envíos con el mouse en movimiento | ≤ 20 ms (RNF-2) | ❌ 96 ms (mediana 8,0 ms, p95 18,4 ms; ver nota) | |
| CPU de Brinquito en reposo | < 1 % (RNF-4) | | |
| RAM de Brinquito | < 80 MB (RNF-4) | | |

Medido con **Ver medición** del icono (1507 latidos y 2000 intervalos entre movimientos). La latencia sale de la mitad
de la ida y vuelta del latido.

**Nota sobre los huecos.** La mediana de 8 ms es el ritmo del propio mouse (125 reportes por segundo). El p95 de 18 ms
y el hueco de 96 ms pueden venir de dos lados: de la mano que va más lento (con un mouse de 125 Hz, moverse despacio
deja huecos de 16, 24 ms…, y la medición cuenta todo intervalo de hasta 100 ms), o de Brinquito, cuando dos
movimientos llegan a menos de 4 ms y el segundo espera al temporizador de Windows, que en la práctica tarda unos
15 ms. Para saberlo hay que medir también cuánto espera cada movimiento dentro de Brinquito.
