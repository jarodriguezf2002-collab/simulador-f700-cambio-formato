# Cambio de Formato Fase 2 TPM · MultiPack Fardellatrice F 700

Simulador 3D en primera persona (Unity) del cambio de formato de la enfardadora MultiPack F 700:
guías, rodillitos, contador de estuches por fila, cepillo, placa roja, rodillo antes de la enfardadora,
placas de los empujadores 1 y 2 (un tornillo Allen cada una), placa dorada con giro excéntrico, film,
sellado, placa de espera y túnel. Productos: Acetaminofén, Ulgarin y Letisan.

## Jugar en línea
Cuando GitHub Pages está activo, el juego queda en:
**https://jarodriguezf2002-collab.github.io/simulador-f700-cambio-formato/**
(funciona en Chrome, Edge o Firefox de computador; haga clic en el juego para controlar la vista).

## Cómo se publica
El flujo `.github/workflows/publicar-web.yml` publica el juego en GitHub Pages cada vez que hay cambios en `main`.
Hay dos formas de alimentarlo:

**A. Subiendo la versión web compilada en su Unity (sin configurar licencias)**
1. Abra este proyecto en Unity 6 (6000.3.x).
2. Menú **F700 → Generar versión web (WebGL)** (la primera vez Unity pedirá instalar el módulo *Web Build Support* desde Unity Hub).
3. Suba el contenido de la carpeta `Build/WebGL` a la carpeta `web/` de este repositorio (debe quedar `web/index.html`).

**B. Compilando automáticamente en GitHub (necesita su licencia de Unity)**
En *Settings → Secrets and variables → Actions* cree los secretos:
- `UNITY_EMAIL` y `UNITY_PASSWORD`: los de su cuenta de Unity.
- `UNITY_LICENSE`: el contenido del archivo de licencia `Unity_lic.ulf`
  (Windows: `C:\ProgramData\Unity\Unity_lic.ulf`).

En ambos casos, en *Settings → Pages* la fuente debe ser **GitHub Actions**.

## Jugar en el editor
Abra el proyecto en Unity, espere a que se cree la escena `Assets/Scenes/F700_Simulacion.unity` y pulse **Play**.
El simulador está en un solo archivo: `Assets/F700Simulador.cs`.
