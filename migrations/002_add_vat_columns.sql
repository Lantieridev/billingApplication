-- Migration 002: Add Impuesto to dbo.Facturas and TasaIva to dbo.DetallesFactura (Issue #18)
-- Existing invoices are migrated with Impuesto = 0 and Total = Subtotal.

IF COL_LENGTH('dbo.Facturas', 'Impuesto') IS NULL
BEGIN
    ALTER TABLE dbo.Facturas
    ADD Impuesto DECIMAL(18,2) NOT NULL
        CONSTRAINT DF_Facturas_Impuesto DEFAULT (0)
        CONSTRAINT CK_Facturas_Impuesto CHECK (Impuesto >= 0);

    UPDATE dbo.Facturas
    SET Impuesto = 0,
        Total = Subtotal;
END
GO

IF COL_LENGTH('dbo.DetallesFactura', 'TasaIva') IS NULL
BEGIN
    ALTER TABLE dbo.DetallesFactura
    ADD TasaIva DECIMAL(5,2) NOT NULL
        CONSTRAINT DF_DetallesFactura_TasaIva DEFAULT (0)
        CONSTRAINT CK_DetallesFactura_TasaIva CHECK (TasaIva IN (0, 10.5, 21, 27));
END
GO
