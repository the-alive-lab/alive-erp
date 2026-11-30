# Alive ERP

**Open & Transparent First.**

> Don't ask for trust. Provide the means to verify.

ERP experimental para organizaciones abiertas por diseño. La primera realización representa afirmaciones institucionales, sus fundamentos, revisiones y proyecciones publicables. No certifica hechos jurídicos, no sustituye contabilidad formal y no está aprobado para producción.

## Ejecutar localmente

Requiere SDK .NET 10 y acceso a NuGet para la restauración inicial. VSlices Spaces y Work se fijan exactamente en 0.6.0-preview.2. No requiere un servicio externo, una base de datos cloud ni una suscripción.

En PowerShell:

    dotnet restore AliveErp.slnx
    dotnet build AliveErp.slnx -c Release --no-restore
    $env:ASPNETCORE_ENVIRONMENT = "Development"
    $env:ALIVE_ERP_OPERATOR_PASSWORD = "<contraseña local de al menos 16 caracteres>"
    dotnet run --project src/AliveErp.Web -- --urls http://127.0.0.1:5189 --demo=true

En Bash, configurar las mismas variables con export. Abrir http://127.0.0.1:5189. Portal en /, área operacional en /workspace, exportación pública en /api/public/ledger. El login está deshabilitado sin una contraseña configurada de al menos 16 caracteres. No usar el valor de ejemplo como contraseña.

El parámetro --demo=true crea un journal de demostración separado, identificado en todas las páginas y en la respuesta JSON. Sin ese parámetro, la instalación parte vacía. Los datos operacionales se guardan en App_Data/institution y los sintéticos en App_Data/demo. ALIVE_ERP_DATA_DIR permite cambiar la raíz local. No incorporar los journals al repositorio. No publicar esta aplicación en Internet: la autenticación provisional es de un único operador local y no establece identidad institucional individual ni autoridad formal.

## Verificación reproducible

    dotnet run --project tests/AliveErp.Specs -c Release --no-build --no-restore
    bash scripts/smoke.sh

El script HTTP requiere Bash, curl y Python 3, y utiliza un directorio temporal y credenciales sintéticas. El workflow Verify Alive ERP ejecuta las mismas comprobaciones en un runner estándar público.

## Continuidad

- [Diseño, límites y evidencia](docs/development/decisions.md)
- [Escenario de aceptación](docs/development/acceptance.md)
- [Estado de ejecución y reanudación](docs/development/execution-state.md)

La licencia open source concreta requiere decisión institucional; repositorio público no equivale a licencia. No se ha adoptado ninguna por defecto.
