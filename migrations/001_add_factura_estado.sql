-- Migration 001: Add Estado column to dbo.Facturas (Issue #17)
-- Invoices are never hard-deleted; they transition from 'Emitida' to 'Anulada'.

IF COL_LENGTH('dbo.Facturas', 'Estado') IS NULL
BEGIN
    ALTER TABLE dbo.Facturas
    ADD Estado NVARCHAR(20) NOT NULL
        CONSTRAINT DF_Facturas_Estado DEFAULT ('Emitida')
        CONSTRAINT CK_Facturas_Estado CHECK (Estado IN ('Emitida', 'Anulada'));
END
GO
