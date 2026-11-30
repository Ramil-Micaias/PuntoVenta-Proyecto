USE GU_Tercero;
GO

-- Permisos del sistema. El programa no pregunta por el nombre del rol: pregunta si el usuario
-- tiene el permiso. Que permisos tiene cada rol se guarda en RolPermiso.

IF NOT EXISTS (SELECT 1 FROM Permisos WHERE Codigo = 'GESTION_USUARIOS')
    INSERT INTO Permisos (Codigo, Descripcion, Modulo, Activo)
    VALUES ('GESTION_USUARIOS', N'Alta, modificación, baja y desbloqueo de usuarios', N'Usuarios', 1);

IF NOT EXISTS (SELECT 1 FROM Permisos WHERE Codigo = 'GESTION_PRODUCTOS')
    INSERT INTO Permisos (Codigo, Descripcion, Modulo, Activo)
    VALUES ('GESTION_PRODUCTOS', N'Alta, modificación y baja de productos y categorías', N'Productos', 1);

IF NOT EXISTS (SELECT 1 FROM Permisos WHERE Codigo = 'CONSULTA_STOCK')
    INSERT INTO Permisos (Codigo, Descripcion, Modulo, Activo)
    VALUES ('CONSULTA_STOCK', N'Consultar el stock de productos', N'Productos', 1);

IF NOT EXISTS (SELECT 1 FROM Permisos WHERE Codigo = 'VER_PRECIO_COSTO')
    INSERT INTO Permisos (Codigo, Descripcion, Modulo, Activo)
    VALUES ('VER_PRECIO_COSTO', N'Ver el precio de costo en la consulta de stock', N'Productos', 1);

IF NOT EXISTS (SELECT 1 FROM Permisos WHERE Codigo = 'GESTION_PROVEEDORES')
    INSERT INTO Permisos (Codigo, Descripcion, Modulo, Activo)
    VALUES ('GESTION_PROVEEDORES', N'Alta, modificación y baja de proveedores', N'Proveedores', 1);

IF NOT EXISTS (SELECT 1 FROM Permisos WHERE Codigo = 'VENTAS')
    INSERT INTO Permisos (Codigo, Descripcion, Modulo, Activo)
    VALUES ('VENTAS', N'Registrar ventas', N'Ventas', 1);

IF NOT EXISTS (SELECT 1 FROM Permisos WHERE Codigo = 'COMPRAS')
    INSERT INTO Permisos (Codigo, Descripcion, Modulo, Activo)
    VALUES ('COMPRAS', N'Registrar compras a proveedores', N'Compras', 1);

IF NOT EXISTS (SELECT 1 FROM Permisos WHERE Codigo = 'CAJA')
    INSERT INTO Permisos (Codigo, Descripcion, Modulo, Activo)
    VALUES ('CAJA', N'Abrir, cerrar y registrar movimientos de la caja diaria', N'Caja', 1);

IF NOT EXISTS (SELECT 1 FROM Permisos WHERE Codigo = 'HISTORIAL_CAJA')
    INSERT INTO Permisos (Codigo, Descripcion, Modulo, Activo)
    VALUES ('HISTORIAL_CAJA', N'Consultar el historial de cajas', N'Caja', 1);

IF NOT EXISTS (SELECT 1 FROM Permisos WHERE Codigo = 'TALLER')
    INSERT INTO Permisos (Codigo, Descripcion, Modulo, Activo)
    VALUES ('TALLER', N'Gestionar clientes, equipos y órdenes de reparación', N'Taller', 1);

IF NOT EXISTS (SELECT 1 FROM Permisos WHERE Codigo = 'TECNICO_TALLER')
    INSERT INTO Permisos (Codigo, Descripcion, Modulo, Activo)
    VALUES ('TECNICO_TALLER', N'Trabaja como técnico: se le asignan reparaciones y ve su resumen y comisión', N'Taller', 1);

IF NOT EXISTS (SELECT 1 FROM Permisos WHERE Codigo = 'CONFIGURACION')
    INSERT INTO Permisos (Codigo, Descripcion, Modulo, Activo)
    VALUES ('CONFIGURACION', N'Modificar la configuración del sistema y generar backups', N'Configuración', 1);

IF NOT EXISTS (SELECT 1 FROM Permisos WHERE Codigo = 'VER_BITACORA')
    INSERT INTO Permisos (Codigo, Descripcion, Modulo, Activo)
    VALUES ('VER_BITACORA', N'Consultar la bitácora del sistema', N'Bitácora', 1);
GO

-- Carga inicial: permisos de los roles que vienen con el sistema (solo los que todavia no tienen).
-- Es el unico lugar donde aparece el nombre del rol, y es solo para cargar los datos la primera vez.
INSERT INTO RolPermiso (Id_Rol, Id_Permiso, Activo)
SELECT R.Id_Rol, P.Id_Permiso, 1
FROM Rol R
INNER JOIN Permisos P ON
       (R.Nombre_Rol = 'Administrador' AND P.Codigo IN ('GESTION_USUARIOS', 'GESTION_PRODUCTOS', 'CONSULTA_STOCK',
                                                       'VER_PRECIO_COSTO', 'GESTION_PROVEEDORES', 'VENTAS', 'COMPRAS',
                                                       'CAJA', 'HISTORIAL_CAJA', 'TALLER', 'CONFIGURACION', 'VER_BITACORA'))
    OR (R.Nombre_Rol = 'Vendedor' AND P.Codigo IN ('CONSULTA_STOCK', 'VENTAS', 'CAJA'))
    OR (R.Nombre_Rol = 'Tecnico' AND P.Codigo IN ('CONSULTA_STOCK', 'TALLER', 'TECNICO_TALLER'))
WHERE NOT EXISTS (SELECT 1 FROM RolPermiso RP WHERE RP.Id_Rol = R.Id_Rol AND RP.Id_Permiso = P.Id_Permiso);
GO

-- reemplazado por sp_ObtenerPermisosUsuario (ahora se traen todos los permisos juntos al iniciar sesion)
DROP PROCEDURE IF EXISTS sp_UsuarioTienePermiso;
GO

-- Codigos de los permisos que tiene un usuario: los de su rol mas los que se le dieron a el,
-- sin los que se le quitaron a el (lo que diga UsuarioPermiso manda sobre RolPermiso)
CREATE OR ALTER PROCEDURE sp_ObtenerPermisosUsuario
    @Id_Usuario INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT P.Codigo
    FROM Permisos P
    WHERE P.Activo = 1
      AND (
            EXISTS (SELECT 1 FROM UsuarioPermiso UP
                    WHERE UP.Id_Usuario = @Id_Usuario AND UP.Id_Permiso = P.Id_Permiso AND UP.Concedido = 1)
         OR (
                NOT EXISTS (SELECT 1 FROM UsuarioPermiso UP
                            WHERE UP.Id_Usuario = @Id_Usuario AND UP.Id_Permiso = P.Id_Permiso)
            AND EXISTS (SELECT 1 FROM UsuarioRol UR
                        INNER JOIN RolPermiso RP ON RP.Id_Rol = UR.Id_Rol AND RP.Activo = 1
                        WHERE UR.Id_Usuario = @Id_Usuario AND RP.Id_Permiso = P.Id_Permiso)
            )
          )
    ORDER BY P.Codigo;
END
GO

-- Tecnicos para asignar reparaciones: los usuarios activos que tienen el permiso TECNICO_TALLER
-- (por su rol o dado a ellos). No importa como se llame el rol.
CREATE OR ALTER PROCEDURE sp_ObtenerTecnicos
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Id_Permiso INT = (SELECT Id_Permiso FROM Permisos WHERE Codigo = 'TECNICO_TALLER' AND Activo = 1);

    SELECT
        u.Id_Usuario,
        p.Apellido + ', ' + p.Nombre + ' (' + u.Nombre_Usuario + ')' AS Tecnico
    FROM Usuario u
    INNER JOIN Persona p ON p.Id_Persona = u.Id_Persona
    WHERE u.Activo = 1
      AND (
            EXISTS (SELECT 1 FROM UsuarioPermiso UP
                    WHERE UP.Id_Usuario = u.Id_Usuario AND UP.Id_Permiso = @Id_Permiso AND UP.Concedido = 1)
         OR (
                NOT EXISTS (SELECT 1 FROM UsuarioPermiso UP
                            WHERE UP.Id_Usuario = u.Id_Usuario AND UP.Id_Permiso = @Id_Permiso)
            AND EXISTS (SELECT 1 FROM UsuarioRol UR
                        INNER JOIN RolPermiso RP ON RP.Id_Rol = UR.Id_Rol AND RP.Activo = 1
                        WHERE UR.Id_Usuario = u.Id_Usuario AND RP.Id_Permiso = @Id_Permiso)
            )
          )
    ORDER BY p.Apellido, p.Nombre;
END
GO

-- Se fija si despues de cambiar un usuario (rol, activo o bloqueado) sigue habiendo al menos un usuario
-- activo y sin bloquear que pueda administrar usuarios (permiso GESTION_USUARIOS). Si no quedara ninguno,
-- nadie podria volver a activar a los demas. Los parametros en NULL mantienen el valor actual.
-- Devuelve 1 si queda alguno, 0 si no.
CREATE OR ALTER PROCEDURE sp_QuedaUsuarioQueAdministre
    @Id_Usuario INT,
    @Id_Rol INT = NULL,
    @Activo BIT = NULL,
    @Bloqueado BIT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Id_Permiso INT = (SELECT Id_Permiso FROM Permisos WHERE Codigo = 'GESTION_USUARIOS' AND Activo = 1);

    -- 1) otro usuario activo y sin bloquear que tenga el permiso (por su rol o dado a el)
    IF EXISTS (
        SELECT 1
        FROM Usuario U
        WHERE U.Id_Usuario <> @Id_Usuario
          AND U.Activo = 1
          AND U.Bloqueado = 0
          AND (
                EXISTS (SELECT 1 FROM UsuarioPermiso UP
                        WHERE UP.Id_Usuario = U.Id_Usuario AND UP.Id_Permiso = @Id_Permiso AND UP.Concedido = 1)
             OR (
                    NOT EXISTS (SELECT 1 FROM UsuarioPermiso UP
                                WHERE UP.Id_Usuario = U.Id_Usuario AND UP.Id_Permiso = @Id_Permiso)
                AND EXISTS (SELECT 1 FROM UsuarioRol UR
                            INNER JOIN RolPermiso RP ON RP.Id_Rol = UR.Id_Rol AND RP.Activo = 1
                            WHERE UR.Id_Usuario = U.Id_Usuario AND RP.Id_Permiso = @Id_Permiso)
                )
              )
    )
    BEGIN
        SELECT CAST(1 AS BIT) AS Queda;
        RETURN;
    END

    -- 2) si no hay otro, el mismo usuario tiene que seguir activo, sin bloquear y con el permiso despues del cambio
    DECLARE @ActivoFinal BIT, @BloqueadoFinal BIT, @RolFinal INT;

    SELECT @ActivoFinal = ISNULL(@Activo, U.Activo),
           @BloqueadoFinal = ISNULL(@Bloqueado, U.Bloqueado),
           @RolFinal = ISNULL(@Id_Rol, (SELECT TOP 1 UR.Id_Rol FROM UsuarioRol UR WHERE UR.Id_Usuario = U.Id_Usuario))
    FROM Usuario U
    WHERE U.Id_Usuario = @Id_Usuario;

    DECLARE @Concedido BIT = (SELECT Concedido FROM UsuarioPermiso
                              WHERE Id_Usuario = @Id_Usuario AND Id_Permiso = @Id_Permiso);

    IF @ActivoFinal = 1 AND @BloqueadoFinal = 0
       AND (@Concedido = 1
            OR (@Concedido IS NULL AND EXISTS (SELECT 1 FROM RolPermiso
                                               WHERE Id_Rol = @RolFinal AND Id_Permiso = @Id_Permiso AND Activo = 1)))
        SELECT CAST(1 AS BIT) AS Queda;
    ELSE
        SELECT CAST(0 AS BIT) AS Queda;
END
GO
