USE GU_Tercero;
GO

IF NOT EXISTS (SELECT 1 FROM ConfiguracionSistema)
BEGIN
    INSERT INTO ConfiguracionSistema (
        Nombre_Empresa,
        Email_Emisor,
        Min_Caracteres,
        Requiere_Mayusculas,
        Requiere_Numeros,
        Requiere_Especial,
        Habilitar_2fa,
        Validar_DatosPersonales,
        No_repetirPasswords,
        Cantidad_HistorialPasswords,
        Cantidad_Preguntas
    )
    VALUES (
        'Servicio Técnico GU',
        'pinieroesteban01@gmail.com',
        8,
        0,
        0,
        0,
        1,
        1,
        1,
        5,
        3
    );
END;
GO

IF NOT EXISTS (SELECT 1 FROM Rol WHERE Nombre_Rol = 'Administrador')
    INSERT INTO Rol (Nombre_Rol, Activo) VALUES ('Administrador', 1);

IF NOT EXISTS (SELECT 1 FROM Rol WHERE Nombre_Rol = 'Usuario')
    INSERT INTO Rol (Nombre_Rol, Activo, Asignable) VALUES ('Usuario', 1, 0);

-- el rol Usuario no se ofrece al crear o modificar usuarios (solo si todavia no hay ningun rol marcado)
UPDATE Rol SET Asignable = 0 WHERE Nombre_Rol = 'Usuario'
    AND NOT EXISTS (SELECT 1 FROM Rol WHERE Asignable = 0);

IF NOT EXISTS (SELECT 1 FROM Rol WHERE Nombre_Rol = 'Vendedor')
    INSERT INTO Rol (Nombre_Rol, Activo) VALUES ('Vendedor', 1);

IF NOT EXISTS (SELECT 1 FROM Rol WHERE Nombre_Rol = 'Tecnico')
    INSERT INTO Rol (Nombre_Rol, Activo) VALUES ('Tecnico', 1);

IF NOT EXISTS (SELECT 1 FROM TipoCorreo WHERE Descripcion = 'Personal')
    INSERT INTO TipoCorreo (Descripcion, Activo) VALUES ('Personal', 1);

IF NOT EXISTS (SELECT 1 FROM TipoCorreo WHERE Descripcion = 'Laboral')
    INSERT INTO TipoCorreo (Descripcion, Activo) VALUES ('Laboral', 1);

IF NOT EXISTS (SELECT 1 FROM MetodoPago WHERE Nombre = 'Efectivo')
    INSERT INTO MetodoPago (Nombre) VALUES ('Efectivo');

IF NOT EXISTS (SELECT 1 FROM MetodoPago WHERE Nombre = 'Tarjeta de Débito')
    INSERT INTO MetodoPago (Nombre) VALUES ('Tarjeta de Débito');

IF NOT EXISTS (SELECT 1 FROM MetodoPago WHERE Nombre = 'Tarjeta de Crédito')
    INSERT INTO MetodoPago (Nombre) VALUES ('Tarjeta de Crédito');

IF NOT EXISTS (SELECT 1 FROM MetodoPago WHERE Nombre = 'Transferencia Bancaria')
    INSERT INTO MetodoPago (Nombre) VALUES ('Transferencia Bancaria');

IF NOT EXISTS (SELECT 1 FROM MetodoPago WHERE Nombre = 'Mercado Pago')
    INSERT INTO MetodoPago (Nombre) VALUES ('Mercado Pago');
GO

-- EstadoOrden tiene un indice filtrado: para escribir en la tabla hace falta QUOTED_IDENTIFIER ON (sqlcmd lo trae apagado)
SET QUOTED_IDENTIFIER ON;
GO

IF NOT EXISTS (SELECT 1 FROM EstadoOrden WHERE Nombre_Estado = 'Ingresado')
    INSERT INTO EstadoOrden (Nombre_Estado) VALUES ('Ingresado');

IF NOT EXISTS (SELECT 1 FROM EstadoOrden WHERE Nombre_Estado = 'En Diagnóstico')
    INSERT INTO EstadoOrden (Nombre_Estado) VALUES ('En Diagnóstico');

IF NOT EXISTS (SELECT 1 FROM EstadoOrden WHERE Nombre_Estado = 'Presupuestado')
    INSERT INTO EstadoOrden (Nombre_Estado) VALUES ('Presupuestado');

IF NOT EXISTS (SELECT 1 FROM EstadoOrden WHERE Nombre_Estado = 'Aprobado')
    INSERT INTO EstadoOrden (Nombre_Estado) VALUES ('Aprobado');

IF NOT EXISTS (SELECT 1 FROM EstadoOrden WHERE Nombre_Estado = 'En Reparación')
    INSERT INTO EstadoOrden (Nombre_Estado) VALUES ('En Reparación');

IF NOT EXISTS (SELECT 1 FROM EstadoOrden WHERE Nombre_Estado = 'Reparado')
    INSERT INTO EstadoOrden (Nombre_Estado) VALUES ('Reparado');

IF NOT EXISTS (SELECT 1 FROM EstadoOrden WHERE Nombre_Estado = 'Entregado')
    INSERT INTO EstadoOrden (Nombre_Estado) VALUES ('Entregado');

IF NOT EXISTS (SELECT 1 FROM EstadoOrden WHERE Nombre_Estado = 'Cancelado')
    INSERT INTO EstadoOrden (Nombre_Estado) VALUES ('Cancelado');

-- codigos fijos de los estados que tienen reglas en el taller (solo si todavia no tienen)
UPDATE EstadoOrden SET Codigo = 'INGRESADO' WHERE Nombre_Estado = 'Ingresado' AND Codigo IS NULL
    AND NOT EXISTS (SELECT 1 FROM EstadoOrden WHERE Codigo = 'INGRESADO');
UPDATE EstadoOrden SET Codigo = 'REPARADO' WHERE Nombre_Estado = 'Reparado' AND Codigo IS NULL
    AND NOT EXISTS (SELECT 1 FROM EstadoOrden WHERE Codigo = 'REPARADO');
UPDATE EstadoOrden SET Codigo = 'ENTREGADO' WHERE Nombre_Estado = 'Entregado' AND Codigo IS NULL
    AND NOT EXISTS (SELECT 1 FROM EstadoOrden WHERE Codigo = 'ENTREGADO');
UPDATE EstadoOrden SET Codigo = 'CANCELADO' WHERE Nombre_Estado = 'Cancelado' AND Codigo IS NULL
    AND NOT EXISTS (SELECT 1 FROM EstadoOrden WHERE Codigo = 'CANCELADO');

IF NOT EXISTS (SELECT 1 FROM PreguntasSeguridad WHERE Pregunta = '¿Nombre de tu primera mascota?')
    INSERT INTO PreguntasSeguridad (Pregunta, Activo) VALUES ('¿Nombre de tu primera mascota?', 1);

IF NOT EXISTS (SELECT 1 FROM PreguntasSeguridad WHERE Pregunta = '¿Ciudad donde naciste?')
    INSERT INTO PreguntasSeguridad (Pregunta, Activo) VALUES ('¿Ciudad donde naciste?', 1);

IF NOT EXISTS (SELECT 1 FROM PreguntasSeguridad WHERE Pregunta = '¿Comida favorita?')
    INSERT INTO PreguntasSeguridad (Pregunta, Activo) VALUES ('¿Comida favorita?', 1);
GO

IF NOT EXISTS (SELECT 1 FROM Usuario WHERE Nombre_Usuario = 'admin')
BEGIN
    DECLARE @IdPersona INT;
    DECLARE @IdUsuario INT;
    DECLARE @IdRolAdmin INT;
    DECLARE @IdTipoCorreoPersonal INT;

    INSERT INTO Persona (
        Apellido,
        Nombre,
        DNI,
        Fecha_Alta,
        Fecha_Nacimiento,
        Activo
    )
    VALUES (
        'Administrador',
        'Sistema',
        '00000000',
        GETDATE(),
        '2000-01-01',
        1
    );

    SET @IdPersona = SCOPE_IDENTITY();

    INSERT INTO Usuario (
        Id_Persona,
        Nombre_Usuario,
        PasswordHash,
        Fecha_Ultimo_Cambio,
        Debe_Cambiar_Password,
        Es_Primer_Ingreso,
        Fecha_Alta,
        Intentos_Fallidos,
        Bloqueado,
        Fecha_Bloqueo,
        Ultimo_Login,
        Activo
    )
    VALUES (
        @IdPersona,
        'admin',
        '032af98435e4af8ea959c0242b1427191d9c1aeeb485b9db7d99de8c58997e24',
        GETDATE(),
        0,
        1,
        GETDATE(),
        0,
        0,
        NULL,
        NULL,
        1
    );

    SET @IdUsuario = SCOPE_IDENTITY();

    SELECT @IdRolAdmin = Id_Rol FROM Rol WHERE Nombre_Rol = 'Administrador';
    SELECT @IdTipoCorreoPersonal = Id_TipoCorreo FROM TipoCorreo WHERE Descripcion = 'Personal';

    IF @IdRolAdmin IS NOT NULL
    BEGIN
        INSERT INTO UsuarioRol (
            Id_Rol,
            Id_Usuario,
            Fecha_Asignacion
        )
        VALUES (
            @IdRolAdmin,
            @IdUsuario,
            GETDATE()
        );
    END

    IF @IdTipoCorreoPersonal IS NOT NULL
    BEGIN
        INSERT INTO Correo (
            Id_Persona,
            Id_TipoCorreo,
            Direccion_Correo,
            Verificado,
            Activo
        )
        VALUES (
            @IdPersona,
            @IdTipoCorreoPersonal,
            'delzorro00@gmail.com',
            0,
            1
        );
    END
END;
GO

IF NOT EXISTS (SELECT 1 FROM Usuario WHERE Nombre_Usuario = 'vendedor')
BEGIN
    DECLARE @IdPerVend INT;
    DECLARE @IdUsrVend INT;
    DECLARE @IdRolVend INT;
    DECLARE @IdTipoCorreoVend INT;

    INSERT INTO Persona (
        Apellido,
        Nombre,
        DNI,
        Fecha_Alta,
        Fecha_Nacimiento,
        Activo
    )
    VALUES (
        'Vendedor',
        'Sistema',
        '33333333',
        GETDATE(),
        '2000-01-01',
        1
    );

    SET @IdPerVend = SCOPE_IDENTITY();

    INSERT INTO Usuario (
        Id_Persona,
        Nombre_Usuario,
        PasswordHash,
        Fecha_Ultimo_Cambio,
        Debe_Cambiar_Password,
        Es_Primer_Ingreso,
        Fecha_Alta,
        Intentos_Fallidos,
        Bloqueado,
        Fecha_Bloqueo,
        Ultimo_Login,
        Activo
    )
    VALUES (
        @IdPerVend,
        'vendedor',
        '9a3411f8520fb451144cc8731891791313c19816ea2ef851e9e33a61ae1d81cb',
        GETDATE(),
        1,
        0,
        GETDATE(),
        0,
        0,
        NULL,
        NULL,
        1
    );

    SET @IdUsrVend = SCOPE_IDENTITY();

    SELECT @IdRolVend = Id_Rol FROM Rol WHERE Nombre_Rol = 'Vendedor';
    SELECT @IdTipoCorreoVend = Id_TipoCorreo FROM TipoCorreo WHERE Descripcion = 'Personal';

    IF @IdRolVend IS NOT NULL
    BEGIN
        INSERT INTO UsuarioRol (
            Id_Rol,
            Id_Usuario,
            Fecha_Asignacion
        )
        VALUES (
            @IdRolVend,
            @IdUsrVend,
            GETDATE()
        );
    END

    IF @IdTipoCorreoVend IS NOT NULL
    BEGIN
        INSERT INTO Correo (
            Id_Persona,
            Id_TipoCorreo,
            Direccion_Correo,
            Verificado,
            Activo
        )
        VALUES (
            @IdPerVend,
            @IdTipoCorreoVend,
            'delzorro00+1@gmail.com',
            0,
            1
        );
    END
END;
GO

IF NOT EXISTS (SELECT 1 FROM Usuario WHERE Nombre_Usuario = 'tecnico')
BEGIN
    DECLARE @IdPerTec INT;
    DECLARE @IdUsrTec INT;
    DECLARE @IdRolTec INT;
    DECLARE @IdTipoCorreoTec INT;

    INSERT INTO Persona (
        Apellido,
        Nombre,
        DNI,
        Fecha_Alta,
        Fecha_Nacimiento,
        Activo
    )
    VALUES (
        'Tecnico',
        'Sistema',
        '22222222',
        GETDATE(),
        '2000-01-01',
        1
    );

    SET @IdPerTec = SCOPE_IDENTITY();

    INSERT INTO Usuario (
        Id_Persona,
        Nombre_Usuario,
        PasswordHash,
        Fecha_Ultimo_Cambio,
        Debe_Cambiar_Password,
        Es_Primer_Ingreso,
        Fecha_Alta,
        Intentos_Fallidos,
        Bloqueado,
        Fecha_Bloqueo,
        Ultimo_Login,
        Activo
    )
    VALUES (
        @IdPerTec,
        'tecnico',
        'bc0aa6258a4c1e2f00758b4f19f8e0bf4c72216d85f7cfe67d8b6492d7d773df',
        GETDATE(),
        1,
        0,
        GETDATE(),
        0,
        0,
        NULL,
        NULL,
        1
    );

    SET @IdUsrTec = SCOPE_IDENTITY();

    SELECT @IdRolTec = Id_Rol FROM Rol WHERE Nombre_Rol = 'Tecnico';
    SELECT @IdTipoCorreoTec = Id_TipoCorreo FROM TipoCorreo WHERE Descripcion = 'Personal';

    IF @IdRolTec IS NOT NULL
    BEGIN
        INSERT INTO UsuarioRol (
            Id_Rol,
            Id_Usuario,
            Fecha_Asignacion
        )
        VALUES (
            @IdRolTec,
            @IdUsrTec,
            GETDATE()
        );
    END

    IF @IdTipoCorreoTec IS NOT NULL
    BEGIN
        INSERT INTO Correo (
            Id_Persona,
            Id_TipoCorreo,
            Direccion_Correo,
            Verificado,
            Activo
        )
        VALUES (
            @IdPerTec,
            @IdTipoCorreoTec,
            'delzorro00+2@gmail.com',
            0,
            1
        );
    END
END;
GO
