USE GU_Tercero;
GO

CREATE OR ALTER PROCEDURE sp_ObtenerResumenDiario
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Hoy DATE = CAST(GETDATE() AS DATE);

    SELECT
        (SELECT ISNULL(SUM(Total), 0)
         FROM Venta
         WHERE Anulada = 0
           AND CAST(Fecha_Venta AS DATE) = @Hoy) AS Total_Ventas_Dia,

        (SELECT COUNT(*)
         FROM Venta
         WHERE Anulada = 0
           AND CAST(Fecha_Venta AS DATE) = @Hoy) AS Cantidad_Ventas_Dia,

        (SELECT COUNT(*)
         FROM OrdenReparacion o
         INNER JOIN EstadoOrden e ON e.Id_Estado = o.Id_Estado
         WHERE ISNULL(e.Codigo, '') NOT IN ('ENTREGADO', 'CANCELADO')) AS Ordenes_Taller_Activas,

        (SELECT COUNT(*)
         FROM Producto
         WHERE Activo = 1
           AND Stock_Actual <= Stock_Minimo) AS Productos_Stock_Bajo,

        (SELECT ISNULL(SUM(Total), 0)
         FROM Compra
         WHERE Estado = 1
           AND CAST(Fecha_Compra AS DATE) = @Hoy) AS Total_Compras_Dia,

        (SELECT COUNT(*)
         FROM Compra
         WHERE Estado = 1
           AND CAST(Fecha_Compra AS DATE) = @Hoy) AS Cantidad_Compras_Dia;
END;
GO

CREATE OR ALTER PROCEDURE sp_ObtenerResumenTecnico
    @Id_Tecnico INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        (SELECT COUNT(*)
         FROM OrdenReparacion o
         INNER JOIN EstadoOrden e ON e.Id_Estado = o.Id_Estado
         WHERE o.Id_Tecnico = @Id_Tecnico
           AND ISNULL(e.Codigo, '') <> 'CANCELADO') AS Ordenes_Asignadas,

        (SELECT COUNT(*)
         FROM OrdenReparacion o
         INNER JOIN EstadoOrden e ON e.Id_Estado = o.Id_Estado
         WHERE o.Id_Tecnico = @Id_Tecnico
           AND e.Codigo IN ('REPARADO', 'ENTREGADO')) AS Ordenes_Terminadas,

        (SELECT ISNULL(SUM(o.Total_Presupuesto), 0)
         FROM OrdenReparacion o
         INNER JOIN EstadoOrden e ON e.Id_Estado = o.Id_Estado
         WHERE o.Id_Tecnico = @Id_Tecnico
           AND e.Codigo IN ('REPARADO', 'ENTREGADO')) AS Total_Reparaciones;
END;
GO
