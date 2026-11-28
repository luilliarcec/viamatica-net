-- =============================================================================
-- usp_turn_generate_code
-- Genera el siguiente código de turno del día para un tipo de atención:
-- 2 letras del tipo + 4 dígitos secuenciales (AC0001, AC0002, PS0001, ...).
-- La secuencia se reinicia cada día. UPDLOCK + HOLDLOCK serializan la lectura y la
-- actualización de la fila (tipo, día), así que dos turnos simultáneos nunca
-- reciben el mismo número.
-- =============================================================================
CREATE OR ALTER PROCEDURE dbo.usp_turn_generate_code
    @AttentionTypeId VARCHAR(3),
    @TurnDate        DATE,
    @Sequence        INT        OUTPUT,
    @Code            VARCHAR(6) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRANSACTION;

    UPDATE dbo.turnsequence WITH (UPDLOCK, HOLDLOCK)
       SET @Sequence = lastnumber = lastnumber + 1
     WHERE attentiontypeid = @AttentionTypeId
       AND turndate = @TurnDate;

    IF @@ROWCOUNT = 0
    BEGIN
        SET @Sequence = 1;
        INSERT INTO dbo.turnsequence (attentiontypeid, turndate, lastnumber)
        VALUES (@AttentionTypeId, @TurnDate, @Sequence);
    END

    COMMIT TRANSACTION;

    -- Si se supera 9999 el código queda NULL; la API rechaza el turno con un error de negocio.
    SET @Code = CASE
                    WHEN @Sequence <= 9999 THEN @AttentionTypeId + RIGHT('0000' + CAST(@Sequence AS VARCHAR(4)), 4)
                    ELSE NULL
                END;
END
