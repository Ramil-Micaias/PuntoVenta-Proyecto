USE GU_Tercero;
GO

IF COL_LENGTH('Producto', 'Precio_Costo') IS NULL
    ALTER TABLE Producto ADD Precio_Costo DECIMAL(12,2) NULL;
GO

IF COL_LENGTH('Producto', 'Codigo_Barras') IS NULL
    ALTER TABLE Producto ADD Codigo_Barras NVARCHAR(50) NULL;
GO

IF COL_LENGTH('Venta', 'Descuento') IS NULL
    ALTER TABLE Venta ADD Descuento DECIMAL(12,2) NOT NULL DEFAULT 0;
GO

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'PagoVenta')
BEGIN
    CREATE TABLE PagoVenta (
        Id_PagoVenta INT IDENTITY(1,1) PRIMARY KEY,
        Id_Venta INT NOT NULL,
        Id_MetodoPago INT NOT NULL,
        Importe DECIMAL(12,2) NOT NULL,
        FOREIGN KEY (Id_Venta) REFERENCES Venta(Id_Venta),
        FOREIGN KEY (Id_MetodoPago) REFERENCES MetodoPago(Id_MetodoPago),
        CHECK (Importe > 0)
    );
END
GO

INSERT INTO PagoVenta (Id_Venta, Id_MetodoPago, Importe)
SELECT v.Id_Venta, v.Id_MetodoPago, v.Total
FROM Venta v
WHERE v.Total > 0
  AND NOT EXISTS (SELECT 1 FROM PagoVenta pv WHERE pv.Id_Venta = v.Id_Venta);
GO

CREATE OR ALTER FUNCTION dbo.fn_UnMojibake(@texto NVARCHAR(4000))
RETURNS NVARCHAR(4000)
AS
BEGIN
    IF @texto IS NULL
       OR (@texto NOT LIKE N'%' + NCHAR(195) + N'%'
           AND @texto NOT LIKE N'%' + NCHAR(194) + N'%')
        RETURN @texto;

    SET @texto = REPLACE(@texto, NCHAR(195) + NCHAR(161), NCHAR(225));
    SET @texto = REPLACE(@texto, NCHAR(195) + NCHAR(169), NCHAR(233));
    SET @texto = REPLACE(@texto, NCHAR(195) + NCHAR(173), NCHAR(237));
    SET @texto = REPLACE(@texto, NCHAR(195) + NCHAR(179), NCHAR(243));
    SET @texto = REPLACE(@texto, NCHAR(195) + NCHAR(186), NCHAR(250));
    SET @texto = REPLACE(@texto, NCHAR(195) + NCHAR(188), NCHAR(252));
    SET @texto = REPLACE(@texto, NCHAR(195) + NCHAR(177), NCHAR(241));
    SET @texto = REPLACE(@texto, NCHAR(195) + NCHAR(167), NCHAR(231));
    SET @texto = REPLACE(@texto, NCHAR(195) + NCHAR(129), NCHAR(193));
    SET @texto = REPLACE(@texto, NCHAR(195) + NCHAR(137), NCHAR(201));
    SET @texto = REPLACE(@texto, NCHAR(195) + NCHAR(141), NCHAR(205));
    SET @texto = REPLACE(@texto, NCHAR(195) + NCHAR(147), NCHAR(211));
    SET @texto = REPLACE(@texto, NCHAR(195) + NCHAR(154), NCHAR(218));
    SET @texto = REPLACE(@texto, NCHAR(195) + NCHAR(156), NCHAR(220));
    SET @texto = REPLACE(@texto, NCHAR(195) + NCHAR(145), NCHAR(209));
    SET @texto = REPLACE(@texto, NCHAR(194) + NCHAR(161), NCHAR(161));
    SET @texto = REPLACE(@texto, NCHAR(194) + NCHAR(191), NCHAR(191));
    SET @texto = REPLACE(@texto, NCHAR(194) + NCHAR(176), NCHAR(176));
    SET @texto = REPLACE(@texto, NCHAR(194) + NCHAR(186), NCHAR(186));
    SET @texto = REPLACE(@texto, NCHAR(195) + NCHAR(8220), NCHAR(243));

    RETURN @texto;
END
GO

UPDATE MetodoPago
SET Nombre = dbo.fn_UnMojibake(Nombre)
WHERE Nombre LIKE N'%' + NCHAR(195) + N'%';
GO

UPDATE CategoriaProducto
SET Nombre_Categoria = dbo.fn_UnMojibake(Nombre_Categoria)
WHERE Nombre_Categoria LIKE N'%' + NCHAR(195) + N'%';
GO

UPDATE Producto
SET Nombre_Producto = dbo.fn_UnMojibake(Nombre_Producto),
    Descripcion = dbo.fn_UnMojibake(Descripcion)
WHERE ISNULL(Nombre_Producto, N'') LIKE N'%' + NCHAR(195) + N'%'
   OR ISNULL(Descripcion, N'') LIKE N'%' + NCHAR(195) + N'%';
GO

UPDATE Proveedor
SET Razon_Social = dbo.fn_UnMojibake(Razon_Social)
WHERE Razon_Social LIKE N'%' + NCHAR(195) + N'%';
GO

CREATE OR ALTER PROCEDURE sp_ObtenerMetodosPago
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        Id_MetodoPago,
        Nombre
    FROM MetodoPago
    ORDER BY Nombre ASC;
END
GO

CREATE OR ALTER PROCEDURE sp_BuscarProductosPOS
    @Filtro NVARCHAR(100) = '',
    @Id_Categoria INT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SET @Filtro = LTRIM(RTRIM(ISNULL(@Filtro, '')));

    SELECT
        p.Id_Producto,
        ISNULL(
            NULLIF(p.Codigo_Barras, ''),
            CONVERT(NVARCHAR(20), p.Id_Producto)
        ) AS Codigo,
        ISNULL(NULLIF(p.Nombre_Producto, ''), p.Descripcion) AS Producto,
        p.Nombre_Producto,
        p.Descripcion,
        p.Precio_Venta,
        p.Precio_Costo,
        p.Stock_Actual,
        p.Stock_Minimo,
        p.Id_Categoria,
        c.Nombre_Categoria AS NombreCategoria
    FROM Producto p
    INNER JOIN CategoriaProducto c
        ON c.Id_Categoria = p.Id_Categoria
    WHERE p.Activo = 1
      AND (@Id_Categoria IS NULL OR p.Id_Categoria = @Id_Categoria)
      AND (
            @Filtro = ''
         OR ISNULL(p.Nombre_Producto, '') LIKE '%' + @Filtro + '%'
         OR ISNULL(p.Descripcion, '') LIKE '%' + @Filtro + '%'
         OR ISNULL(p.Codigo_Barras, '') LIKE '%' + @Filtro + '%'
      )
    ORDER BY p.Nombre_Producto ASC;
END
GO

CREATE OR ALTER PROCEDURE sp_RegistrarVenta
    @Numero_Factura NVARCHAR(20) = NULL,
    @Id_Cliente INT = NULL,
    @Id_Usuario INT,
    @Id_MetodoPago INT,
    -- importe del descuento: lo calcula la capa de negocio (Venta.CalcularDescuento), la base no lo vuelve a calcular
    @Descuento DECIMAL(12,2) = 0,
    @Fecha DATETIME = NULL,
    @Detalles NVARCHAR(MAX),
    @Pagos NVARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

        IF NOT EXISTS (SELECT 1 FROM Caja
                       WHERE Abierta = 1
                         AND CAST(Fecha_Apertura AS DATE) = CAST(ISNULL(@Fecha, GETDATE()) AS DATE))
        BEGIN
            RAISERROR('No hay una caja abierta. Abra la caja del día en "Caja Diaria" antes de vender.', 16, 1);
        END

        IF NOT EXISTS (SELECT 1 FROM MetodoPago WHERE Id_MetodoPago = @Id_MetodoPago)
        BEGIN
            RAISERROR('El método de pago seleccionado no es válido.', 16, 1);
        END

        IF @Id_Cliente IS NOT NULL
           AND NOT EXISTS (SELECT 1 FROM Cliente WHERE Id_Cliente = @Id_Cliente AND Activo = 1)
        BEGIN
            RAISERROR('El cliente seleccionado no existe o está inactivo.', 16, 1);
        END

        IF NOT EXISTS (SELECT 1 FROM Usuario WHERE Id_Usuario = @Id_Usuario AND Activo = 1)
        BEGIN
            RAISERROR('El usuario vendedor no es válido. Inicie sesión nuevamente.', 16, 1);
        END

        IF @Descuento IS NULL OR @Descuento < 0
        BEGIN
            RAISERROR('El descuento no puede ser negativo.', 16, 1);
        END

        DECLARE @Detalle TABLE (
            Id_Producto INT,
            Cantidad INT,
            Precio DECIMAL(12,2)
        );

        INSERT INTO @Detalle (Id_Producto, Cantidad, Precio)
        SELECT Id_Producto, Cantidad, Precio
        FROM OPENJSON(@Detalles)
        WITH (
            Id_Producto INT '$.Id_Producto',
            Cantidad INT '$.Cantidad',
            Precio DECIMAL(12,2) '$.Precio'
        );

        IF NOT EXISTS (SELECT 1 FROM @Detalle)
        BEGIN
            RAISERROR('La venta no tiene productos agregados.', 16, 1);
        END

        IF EXISTS (SELECT 1 FROM @Detalle WHERE Id_Producto IS NULL OR Cantidad <= 0 OR Precio < 0)
        BEGIN
            RAISERROR('El detalle de la venta contiene datos inválidos.', 16, 1);
        END

        IF EXISTS (
            SELECT 1
            FROM @Detalle d
            LEFT JOIN Producto p ON p.Id_Producto = d.Id_Producto AND p.Activo = 1
            WHERE p.Id_Producto IS NULL
        )
        BEGIN
            RAISERROR('Uno de los productos de la venta no existe o está inactivo.', 16, 1);
        END

        DECLARE @MensajeError NVARCHAR(300);

        -- el precio lo decide la base: si el que viene de la pantalla no es el precio actual del producto se rechaza
        IF EXISTS (
            SELECT 1
            FROM @Detalle d
            INNER JOIN Producto p ON p.Id_Producto = d.Id_Producto
            WHERE d.Precio <> p.Precio_Venta
        )
        BEGIN
            SELECT TOP 1 @MensajeError =
                'El precio de "' + ISNULL(NULLIF(p.Nombre_Producto, ''), p.Descripcion) + '" fue modificado. ' +
                'Precio actual: $' + FORMAT(p.Precio_Venta, 'N2', 'es-AR') + '. Actualice la venta e intente nuevamente.'
            FROM @Detalle d
            INNER JOIN Producto p ON p.Id_Producto = d.Id_Producto
            WHERE d.Precio <> p.Precio_Venta
            ORDER BY p.Nombre_Producto;

            RAISERROR(@MensajeError, 16, 1);
        END

        -- UPDLOCK/HOLDLOCK bloquea los productos hasta el final de la transaccion: si otra caja vende
        -- el mismo producto al mismo tiempo, espera a que esta venta termine y ve el stock ya descontado
        IF EXISTS (
            SELECT 1
            FROM (
                SELECT Id_Producto, SUM(Cantidad) AS Requerido
                FROM @Detalle
                GROUP BY Id_Producto
            ) req
            INNER JOIN Producto p WITH (UPDLOCK, HOLDLOCK) ON p.Id_Producto = req.Id_Producto
            WHERE p.Stock_Actual < req.Requerido
        )
        BEGIN
            SELECT TOP 1 @MensajeError =
                'Stock insuficiente para "' + ISNULL(NULLIF(p.Nombre_Producto, ''), p.Descripcion) + '". ' +
                'Stock disponible: ' + CAST(p.Stock_Actual AS NVARCHAR(10)) +
                ' unidades. Cantidad solicitada: ' + CAST(req.Requerido AS NVARCHAR(10)) + '.'
            FROM (
                SELECT Id_Producto, SUM(Cantidad) AS Requerido
                FROM @Detalle
                GROUP BY Id_Producto
            ) req
            INNER JOIN Producto p ON p.Id_Producto = req.Id_Producto
            WHERE p.Stock_Actual < req.Requerido
            ORDER BY p.Nombre_Producto;

            RAISERROR(@MensajeError, 16, 1);
        END

        DECLARE @Subtotal DECIMAL(12,2);
        DECLARE @MontoDescuento DECIMAL(12,2);
        DECLARE @TotalNeto DECIMAL(12,2);

        SELECT @Subtotal = ISNULL(SUM(Cantidad * Precio), 0)
        FROM @Detalle;

        IF @Subtotal <= 0
        BEGIN
            RAISERROR('El total de la venta debe ser mayor a cero.', 16, 1);
        END

        SET @MontoDescuento = @Descuento;
        SET @TotalNeto = @Subtotal - @MontoDescuento;

        IF @TotalNeto <= 0
        BEGIN
            RAISERROR('El descuento aplicado deja el total de la venta en cero.', 16, 1);
        END

        DECLARE @PagosVenta TABLE (
            Id_MetodoPago INT,
            Importe DECIMAL(12,2)
        );

        IF @Pagos IS NULL OR LTRIM(RTRIM(@Pagos)) = ''
        BEGIN
            INSERT INTO @PagosVenta (Id_MetodoPago, Importe)
            VALUES (@Id_MetodoPago, @TotalNeto);
        END
        ELSE
        BEGIN
            INSERT INTO @PagosVenta (Id_MetodoPago, Importe)
            SELECT Id_MetodoPago, Importe
            FROM OPENJSON(@Pagos)
            WITH (
                Id_MetodoPago INT '$.Id_MetodoPago',
                Importe DECIMAL(12,2) '$.Importe'
            );
        END

        IF NOT EXISTS (SELECT 1 FROM @PagosVenta)
        BEGIN
            RAISERROR('Debe indicar al menos un pago.', 16, 1);
        END

        IF EXISTS (SELECT 1 FROM @PagosVenta WHERE Importe IS NULL OR Importe <= 0)
        BEGIN
            RAISERROR('Cada pago debe tener un importe mayor a cero.', 16, 1);
        END

        IF EXISTS (
            SELECT 1
            FROM @PagosVenta pv
            LEFT JOIN MetodoPago mp ON mp.Id_MetodoPago = pv.Id_MetodoPago
            WHERE mp.Id_MetodoPago IS NULL
        )
        BEGIN
            RAISERROR('Uno de los métodos de pago no es válido.', 16, 1);
        END

        DECLARE @TotalPagos DECIMAL(12,2) = (SELECT SUM(Importe) FROM @PagosVenta);

        IF @TotalPagos <> @TotalNeto
        BEGIN
            DECLARE @MensajePagos NVARCHAR(300) =
                'La suma de los pagos ($' + FORMAT(@TotalPagos, 'N2', 'es-AR') +
                ') no coincide con el total de la venta ($' + FORMAT(@TotalNeto, 'N2', 'es-AR') + ').';
            RAISERROR(@MensajePagos, 16, 1);
        END

        SELECT TOP 1 @Id_MetodoPago = Id_MetodoPago
        FROM @PagosVenta
        ORDER BY Importe DESC;

        DECLARE @IdVenta INT;
        DECLARE @FechaVenta DATETIME = ISNULL(@Fecha, GETDATE());

        INSERT INTO Venta (
            Numero_Factura,
            Id_Cliente,
            Id_Usuario_Vendedor,
            Id_MetodoPago,
            Total,
            Descuento,
            Fecha_Venta,
            Anulada
        )
        VALUES (
            @Numero_Factura,
            @Id_Cliente,
            @Id_Usuario,
            @Id_MetodoPago,
            @TotalNeto,
            @MontoDescuento,
            @FechaVenta,
            0
        );

        SET @IdVenta = SCOPE_IDENTITY();

        IF @Numero_Factura IS NULL OR LTRIM(RTRIM(@Numero_Factura)) = ''
        BEGIN
            UPDATE Venta
            SET Numero_Factura = 'VTA-' + RIGHT('00000000' + CAST(@IdVenta AS NVARCHAR(8)), 8)
            WHERE Id_Venta = @IdVenta;
        END

        INSERT INTO DetalleVenta (Id_Venta, Id_Producto, Cantidad, Precio_Unitario)
        SELECT @IdVenta, Id_Producto, Cantidad, Precio
        FROM @Detalle;

        INSERT INTO PagoVenta (Id_Venta, Id_MetodoPago, Importe)
        SELECT @IdVenta, Id_MetodoPago, SUM(Importe)
        FROM @PagosVenta
        GROUP BY Id_MetodoPago;

        -- se descuenta solo si queda stock, y se controla que se hayan descontado todos los productos
        DECLARE @ProductosVendidos INT = (SELECT COUNT(DISTINCT Id_Producto) FROM @Detalle);

        UPDATE p
        SET p.Stock_Actual = p.Stock_Actual - req.Requerido
        FROM Producto p
        INNER JOIN (
            SELECT Id_Producto, SUM(Cantidad) AS Requerido
            FROM @Detalle
            GROUP BY Id_Producto
        ) req ON p.Id_Producto = req.Id_Producto
        WHERE p.Stock_Actual >= req.Requerido;

        IF @@ROWCOUNT <> @ProductosVendidos
        BEGIN
            RAISERROR('Stock insuficiente: otro usuario vendió uno de los productos mientras se registraba la venta. Revise el stock e intente nuevamente.', 16, 1);
        END

        COMMIT TRANSACTION;

        SELECT
            @IdVenta AS Id_Venta,
            (
                SELECT Numero_Factura
                FROM Venta
                WHERE Id_Venta = @IdVenta
            ) AS Numero_Comprobante,
            @Subtotal AS Subtotal,
            @MontoDescuento AS Descuento,
            @TotalNeto AS Total;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO

-- precio de venta actual de los productos indicados (@Ids es una lista JSON, por ejemplo [1,5,8])
CREATE OR ALTER PROCEDURE sp_ObtenerPreciosVenta
    @Ids NVARCHAR(MAX)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        p.Id_Producto,
        ISNULL(NULLIF(p.Nombre_Producto, ''), p.Descripcion) AS Producto,
        p.Precio_Venta
    FROM Producto p
    INNER JOIN OPENJSON(@Ids) ids ON CAST(ids.[value] AS INT) = p.Id_Producto;
END
GO
