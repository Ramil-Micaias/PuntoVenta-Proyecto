@echo off
chcp 65001 > nul
echo Ejecutando scripts en la base de datos...

sqlcmd -S .\SQLEXPRESS -E -C -f 65001 -i "%~dp001_Tablas.sql"
sqlcmd -S .\SQLEXPRESS -E -C -f 65001 -i "%~dp002_Tabla_ApIBigStored.sql"
sqlcmd -S .\SQLEXPRESS -E -C -f 65001 -i "%~dp003_StoreProcedure.sql"
sqlcmd -S .\SQLEXPRESS -E -C -f 65001 -i "%~dp004_SP_Producto.sql"
sqlcmd -S .\SQLEXPRESS -E -C -f 65001 -i "%~dp005_SP_Proveedor.sql"
sqlcmd -S .\SQLEXPRESS -E -C -f 65001 -i "%~dp006_DatosIniciales.sql"
sqlcmd -S .\SQLEXPRESS -E -C -f 65001 -i "%~dp007_DatosIniciales_ApIBigStored.sql"
sqlcmd -S .\SQLEXPRESS -E -C -f 65001 -i "%~dp008_Categorias_Iniciales.sql"
sqlcmd -S .\SQLEXPRESS -E -C -f 65001 -i "%~dp009_Insertar_Productos.sql"
sqlcmd -S .\SQLEXPRESS -E -C -f 65001 -i "%~dp010_SP_Compra.sql"
sqlcmd -S .\SQLEXPRESS -E -C -f 65001 -i "%~dp011_SP_Venta.sql"
sqlcmd -S .\SQLEXPRESS -E -C -f 65001 -i "%~dp012_SP_Dashboard.sql"
sqlcmd -S .\SQLEXPRESS -E -C -f 65001 -i "%~dp013_SP_Stock.sql"
sqlcmd -S .\SQLEXPRESS -E -C -f 65001 -i "%~dp014_SP_Taller.sql"
sqlcmd -S .\SQLEXPRESS -E -C -f 65001 -i "%~dp015_SP_Caja.sql"
sqlcmd -S .\SQLEXPRESS -E -C -f 65001 -i "%~dp016_SP_2FA.sql"
sqlcmd -S .\SQLEXPRESS -E -C -f 65001 -i "%~dp018_SP_Backup.sql"
sqlcmd -S .\SQLEXPRESS -E -C -f 65001 -i "%~dp019_SP_Bitacora.sql"
sqlcmd -S .\SQLEXPRESS -E -C -f 65001 -i "%~dp020_DigitoVerificador_Password.sql"
sqlcmd -S .\SQLEXPRESS -E -C -f 65001 -i "%~dp021_SP_Validaciones_Usuario.sql"
sqlcmd -S .\SQLEXPRESS -E -C -f 65001 -i "%~dp022_Limpieza_SP_Sin_Uso.sql"
sqlcmd -S .\SQLEXPRESS -E -C -f 65001 -i "%~dp023_SP_Permisos.sql"

echo.
echo ¡Proceso terminado con exito!
pause
