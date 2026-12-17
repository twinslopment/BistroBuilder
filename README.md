# Bistro Builder — Editor V2 aprobado

Proyecto completo de integración del juego con el Editor V2 actual. Esta rama
reúne el inicio Ivory, catálogo e inspector, construcción y superficies, K2 breve,
gestión, recursos publicados y el Barrio de los Tilos con su clima actual.

**Rama:** `integration/editor-v2-approved`.
**Unity:** `6000.3.19f1`.

## Abrir el proyecto

En Unity Hub, añade **`Integration/ApprovedEditorV2/UnityProject`**. No añadas la
raíz del repositorio como si fuera otro proyecto Unity.

```powershell
git -c core.longpaths=true clone --branch integration/editor-v2-approved https://github.com/twinslopment/BistroBuilder.git BB_EditorV2
cd BB_EditorV2
git config core.longpaths true
git lfs install
git lfs pull
```

Los modelos y las mallas grandes se incluyen mediante Git LFS. Los GUID y los
bytes aprobados se conservan, incluida la instantánea de escena que valida la build.

## Compilar y probar

```powershell
./Tools/UIVisualMigration/BuildApprovedPreview.ps1 -RunQa
```

El constructor usa directamente la integración guardada en esta rama. No lee
`Assets` de otro checkout ni vuelve a aplicar plantillas antiguas. Se necesita
Unity 6000.3.19f1 con Windows Build Support. `-UnityPath` permite elegir el editor.
Para verificar los efectos del barrio, usa `-NeighborhoodQa`.

La build se genera en `Builds/BistroBuilder_EditorV2_Efectos_20261201`. El lanzador
`ABRIR_BISTRO_BUILDER_UI_APROBADA.cmd` abre el juego desde su inicio normal Ivory,
sin saltos de previsualización ni argumentos QA. Los ejecutables y las cachés se
generan localmente y no se guardan en Git.

```powershell
python ./Tools/EditorV2/VerifySnapshot.py
```

La comprobación SHA-256 compara las fuentes y los recursos de esta copia con la
instantánea registrada al separarla. No sustituye una prueba funcional o visual.

[Memoria de trabajo y procedencia](docs/00_PRODUCT/EDITOR_V2_WORKSPACE.md) ·
[Recuperación histórica del inicio aprobado](docs/UI_APPROVED_STARTUP_RECOVERY.md) ·
[Proyecto Unity y evidencia anterior](Integration/ApprovedEditorV2/README.md).
