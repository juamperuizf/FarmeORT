# DA2-OBLIG-305773-322645-318321

## Main

![Build - Test - Main](https://github.com/IngSoft-DA2/305773-322645-318321/actions/workflows/build-test.yml/badge.svg?branch=main&event=push)
![Code Analysis - Main](https://github.com/IngSoft-DA2/305773-322645-318321/actions/workflows/code-analysis.yml/badge.svg?branch=main&event=push)

## Develop

![Build - Test - Develop](https://github.com/IngSoft-DA2/305773-322645-318321/actions/workflows/build-test.yml/badge.svg?branch=develop&event=push)
![Code Analysis - Develop](https://github.com/IngSoft-DA2/305773-322645-318321/actions/workflows/code-analysis.yml/badge.svg?branch=develop&event=push)

## Pruebas

Las pruebas habituales usan mocks para las dependencias de los servicios y SQLite en memoria para los repositorios:

```powershell
dotnet test FarmeOrt.sln --filter "TestCategory!=SqlServer"
```

Las pruebas de integración de inscripciones también comprueban HTTP, los servicios y la persistencia real en SQL Server. Se ejecutan por separado, con la conexión local ya configurada en el archivo ignorado `WebApi/appsettings.Development.json`:

```powershell
$configuracion = Get-Content WebApi/appsettings.Development.json -Raw | ConvertFrom-Json
$env:FARMEORT_TEST_SQLSERVER_CONNECTION = $configuracion.ConnectionStrings.FarmeOrt
try {
    dotnet test TestAPI/TestAPI.csproj --filter "TestCategory=SqlServer"
} finally {
    Remove-Item Env:FARMEORT_TEST_SQLSERVER_CONNECTION
}
```

El usuario de SQL Server debe poder crear y eliminar bases de prueba. Cada caso reemplaza el nombre de la base de la conexión por `FarmeOrt_Pr12_Test_<identificador>`, aplica las migraciones allí y elimina esa base al terminar. No utiliza los datos de `FarmeOrt`.

La categoría `SqlServer` comprueba el historial de cancelación y reinscripción, el alcance por rol y las carreras por el último cupo, por una inscripción duplicada y contra modificaciones de cupo o habilidades requeridas. Una barrera en el repositorio de prueba hace que ambas transacciones lean antes de escribir: las consultas y escrituras siguen ejecutándose en SQL Server, con conexiones y contextos independientes. Así se verifica el deadlock y que el reintento repita las validaciones, en lugar de depender del orden casual de ejecución.

Sin `FARMEORT_TEST_SQLSERVER_CONNECTION`, esas pruebas quedan inconclusas/omitidas; la suite habitual no requiere SQL Server. Las migraciones de la base de desarrollo se aplican manualmente por separado.
