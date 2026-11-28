-- =============================================================================
-- usp_welcome_attended_turns
-- Total de turnos atendidos en un rango (el día actual en la bienvenida) según el rol:
--   CAJERO: los que atendió el usuario.
--   GESTOR: los turnos que el usuario asignó y que los cajeros atendieron.
--   ADMIN:  todos los turnos atendidos.
-- =============================================================================
CREATE OR ALTER PROCEDURE dbo.usp_welcome_attended_turns
    @UserId   INT,
    @RoleCode VARCHAR(10),
    @From     DATETIMEOFFSET,
    @To       DATETIMEOFFSET
AS
BEGIN
    SET NOCOUNT ON;

    SELECT COUNT(*) AS AttendedTurns
      FROM dbo.attention a
      JOIN dbo.turn t ON t.turnid = a.turn_turnid
     WHERE a.isdeleted = 0
       AND t.isdeleted = 0
       AND a.attentionstatus_statusid = 2          -- Atendida
       AND a.finishedat >= @From
       AND a.finishedat <  @To
       AND (    @RoleCode = 'ADMIN'
            OR (@RoleCode = 'GESTOR' AND t.usergestorid = @UserId)
            OR (@RoleCode = 'CAJERO' AND a.userid = @UserId));
END
