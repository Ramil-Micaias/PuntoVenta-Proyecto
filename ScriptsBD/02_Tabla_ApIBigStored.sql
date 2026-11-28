USE GU_Tercero;
GO

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Cliente')
BEGIN
    CREATE TABLE Cliente (
        Id_Cliente INT IDENTITY(1,1) PRIMARY KEY,
        Id_Persona INT NOT NULL UNIQUE,
        Observaciones NVARCHAR(255) NULL,
        Fecha_Alta DATETIME DEFAULT GETDATE() NOT NULL,
        Activo BIT DEFAULT 1 NOT NULL,
        FOREIGN KEY (Id_Persona) REFERENCES Persona(Id_Persona)
    );
END
GO

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Equipo')
BEGIN
    CREATE TABLE Equipo (
        Id_Equipo INT IDENTITY(1,1) PRIMARY KEY,
        Id_Cliente INT NOT NULL,
        Tipo_Dispositivo NVARCHAR(50) NOT NULL,
        Marca NVARCHAR(50) NOT NULL,
        Modelo NVARCHAR(80) NOT NULL,
        Numero_Serie NVARCHAR(50) NULL,
        IMEI NVARCHAR(20) NULL,
        Color NVARCHAR(30) NULL,
        Fecha_Registro DATETIME DEFAULT GETDATE() NOT NULL,
        Activo BIT DEFAULT 1 NOT NULL,
        FOREIGN KEY (Id_Cliente) REFERENCES Cliente(Id_Cliente)
    );
END
GO

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Proveedor')
BEGIN
    CREATE TABLE Proveedor (
        Id_Proveedor INT IDENTITY(1,1) PRIMARY KEY,
        Razon_Social NVARCHAR(100) NOT NULL,
        CUIT NVARCHAR(20) NULL UNIQUE,
        Telefono NVARCHAR(30) NULL,
        Email NVARCHAR(100) NULL,
        Direccion NVARCHAR(150) NULL,
        Fecha_Alta DATETIME DEFAULT GETDATE() NOT NULL,
        Activo BIT DEFAULT 1 NOT NULL
    );
END
GO

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'CategoriaProducto')
BEGIN
    CREATE TABLE CategoriaProducto (
        Id_Categoria INT IDENTITY(1,1) PRIMARY KEY,
        Nombre_Categoria NVARCHAR(50) NOT NULL UNIQUE,
        Activo BIT DEFAULT 1 NOT NULL
    );
END
GO

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Producto')
BEGIN
    CREATE TABLE Producto (
        Id_Producto INT IDENTITY(1,1) PRIMARY KEY,
        Id_Categoria INT NOT NULL,
        Nombre_Producto NVARCHAR(50) NULL,
        Descripcion NVARCHAR(120) NOT NULL,
        Precio_Venta DECIMAL(12,2) NOT NULL,
        Stock_Actual INT DEFAULT 0 NOT NULL,
        Stock_Minimo INT DEFAULT 2 NOT NULL,
        Activo BIT DEFAULT 1 NOT NULL,
        FOREIGN KEY (Id_Categoria) REFERENCES CategoriaProducto(Id_Categoria)
    );
END
GO

IF COL_LENGTH('Producto', 'Es_Repuesto') IS NOT NULL
BEGIN
    DECLARE @Restriccion NVARCHAR(200) = (
        SELECT dc.name
        FROM sys.default_constraints dc
        WHERE dc.parent_object_id = OBJECT_ID('Producto')
          AND COL_NAME(dc.parent_object_id, dc.parent_column_id) = 'Es_Repuesto'
    );

    IF @Restriccion IS NOT NULL
        EXEC('ALTER TABLE Producto DROP CONSTRAINT ' + @Restriccion);

    ALTER TABLE Producto DROP COLUMN Es_Repuesto;
END
GO

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'ProductoProveedor')
BEGIN
    CREATE TABLE ProductoProveedor (
        Id_ProductoProveedor INT IDENTITY(1,1) PRIMARY KEY,
        Id_Producto INT NOT NULL,
        Id_Proveedor INT NOT NULL,
        Activo BIT DEFAULT 1 NOT NULL,
        FOREIGN KEY (Id_Producto) REFERENCES Producto(Id_Producto),
        FOREIGN KEY (Id_Proveedor) REFERENCES Proveedor(Id_Proveedor),
        UNIQUE (Id_Producto, Id_Proveedor)
    );
END
GO

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'EstadoOrden')
BEGIN
    CREATE TABLE EstadoOrden (
        Id_Estado INT IDENTITY(1,1) PRIMARY KEY,
        Nombre_Estado NVARCHAR(40) NOT NULL UNIQUE
    );
END
GO

-- codigo fijo del estado: las reglas del taller usan el codigo y no el nombre,
-- asi el nombre que se muestra se puede cambiar sin que las reglas dejen de funcionar
IF COL_LENGTH('EstadoOrden', 'Codigo') IS NULL
    ALTER TABLE EstadoOrden ADD Codigo NVARCHAR(20) NULL;
GO

-- el indice filtrado necesita QUOTED_IDENTIFIER ON (sqlcmd lo trae apagado)
SET QUOTED_IDENTIFIER ON;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_EstadoOrden_Codigo')
    CREATE UNIQUE INDEX UX_EstadoOrden_Codigo ON EstadoOrden (Codigo) WHERE Codigo IS NOT NULL;
GO

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'OrdenReparacion')
BEGIN
    CREATE TABLE OrdenReparacion (
        Id_Orden INT IDENTITY(1,1) PRIMARY KEY,
        Id_Equipo INT NOT NULL,
        Id_Tecnico INT NULL,
        Id_Usuario_Recepcion INT NOT NULL,
        Id_Estado INT DEFAULT 1 NOT NULL,
        Falla_Declarada NVARCHAR(500) NOT NULL,
        Patron_Clave_Desbloqueo NVARCHAR(50) NULL,
        Diagnostico_Tecnico NVARCHAR(500) NULL,
        Costo_Mano_Obra DECIMAL(12,2) DEFAULT 0 NOT NULL,
        Total_Presupuesto DECIMAL(12,2) DEFAULT 0 NOT NULL,
        Fecha_Ingreso DATETIME DEFAULT GETDATE() NOT NULL,
        Fecha_Prometida DATE NULL,
        Fecha_Finalizado DATETIME NULL,
        Fecha_Entrega DATETIME NULL,
        FOREIGN KEY (Id_Equipo) REFERENCES Equipo(Id_Equipo),
        FOREIGN KEY (Id_Tecnico) REFERENCES Usuario(Id_Usuario),
        FOREIGN KEY (Id_Usuario_Recepcion) REFERENCES Usuario(Id_Usuario),
        FOREIGN KEY (Id_Estado) REFERENCES EstadoOrden(Id_Estado)
    );
END
GO

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'DetalleOrdenRepuesto')
BEGIN
    CREATE TABLE DetalleOrdenRepuesto (
        Id_DetalleRepuesto INT IDENTITY(1,1) PRIMARY KEY,
        Id_Orden INT NOT NULL,
        Id_Producto INT NOT NULL,
        Cantidad INT DEFAULT 1 NOT NULL,
        Precio_Unitario DECIMAL(12,2) NOT NULL,
        Subtotal AS (Cantidad * Precio_Unitario),
        FOREIGN KEY (Id_Orden) REFERENCES OrdenReparacion(Id_Orden),
        FOREIGN KEY (Id_Producto) REFERENCES Producto(Id_Producto)
    );
END
GO

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'MetodoPago')
BEGIN
    CREATE TABLE MetodoPago (
        Id_MetodoPago INT IDENTITY(1,1) PRIMARY KEY,
        Nombre NVARCHAR(50) NOT NULL UNIQUE
    );
END
GO

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Venta')
BEGIN
    CREATE TABLE Venta (
        Id_Venta INT IDENTITY(1,1) PRIMARY KEY,
        Numero_Factura NVARCHAR(20) NULL,
        Id_Cliente INT NULL,
        Id_Usuario_Vendedor INT NOT NULL,
        Id_MetodoPago INT NOT NULL,
        Id_Orden_Reparacion INT NULL,
        Total DECIMAL(12,2) NOT NULL,
        Fecha_Venta DATETIME DEFAULT GETDATE() NOT NULL,
        Anulada BIT DEFAULT 0 NOT NULL,
        FOREIGN KEY (Id_Cliente) REFERENCES Cliente(Id_Cliente),
        FOREIGN KEY (Id_Usuario_Vendedor) REFERENCES Usuario(Id_Usuario),
        FOREIGN KEY (Id_MetodoPago) REFERENCES MetodoPago(Id_MetodoPago),
        FOREIGN KEY (Id_Orden_Reparacion) REFERENCES OrdenReparacion(Id_Orden)
    );
END
GO

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'DetalleVenta')
BEGIN
    CREATE TABLE DetalleVenta (
        Id_DetalleVenta INT IDENTITY(1,1) PRIMARY KEY,
        Id_Venta INT NOT NULL,
        Id_Producto INT NOT NULL,
        Cantidad INT NOT NULL,
        Precio_Unitario DECIMAL(12,2) NOT NULL,
        Subtotal AS (Cantidad * Precio_Unitario),
        FOREIGN KEY (Id_Venta) REFERENCES Venta(Id_Venta),
        FOREIGN KEY (Id_Producto) REFERENCES Producto(Id_Producto)
    );
END
GO

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Compra')
BEGIN
    CREATE TABLE Compra (
        Id_Compra INT IDENTITY(1,1) PRIMARY KEY,
        Numero_Comprobante NVARCHAR(50) NULL,
        Id_Proveedor INT NOT NULL,
        Id_Usuario INT NOT NULL,
        Id_MetodoPago INT NOT NULL,
        Total DECIMAL(12,2) NOT NULL,
        Fecha_Compra DATETIME DEFAULT GETDATE() NOT NULL,
        Estado BIT DEFAULT 1 NOT NULL,
        FOREIGN KEY (Id_Proveedor) REFERENCES Proveedor(Id_Proveedor),
        FOREIGN KEY (Id_Usuario) REFERENCES Usuario(Id_Usuario),
        FOREIGN KEY (Id_MetodoPago) REFERENCES MetodoPago(Id_MetodoPago)
    );
END
GO

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'DetalleCompra')
BEGIN
    CREATE TABLE DetalleCompra (
        Id_DetalleCompra INT IDENTITY(1,1) PRIMARY KEY,
        Id_Compra INT NOT NULL,
        Id_Producto INT NOT NULL,
        Cantidad INT NOT NULL,
        Precio_Costo_Unitario DECIMAL(12,2) NOT NULL,
        Subtotal AS (Cantidad * Precio_Costo_Unitario),
        FOREIGN KEY (Id_Compra) REFERENCES Compra(Id_Compra),
        FOREIGN KEY (Id_Producto) REFERENCES Producto(Id_Producto)
    );
END
GO
