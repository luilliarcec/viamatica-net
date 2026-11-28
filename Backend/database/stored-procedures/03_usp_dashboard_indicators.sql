-- =============================================================================
-- usp_dashboard_indicators
-- Indicadores del dashboard del administrador para un rango de fechas.
-- Devuelve 4 result sets:
--   1. Usuarios por estado y con/sin sesión activa.
--   2. Por caja: turnos creados, atendidos y cancelados.
--   3. Por cajero: atenciones, atendidas y canceladas.
--   4. Por gestor: turnos asignados y atendidos.
-- =============================================================================
CREATE OR ALTER PROCEDURE dbo.usp_dashboard_indicators
    @From DATETIMEOFFSET,
    @To   DATETIMEOFFSET,
    @Now  DATETIMEOFFSET
AS
BEGIN
    SET NOCOUNT ON;

    -- 1. Usuarios
    SELECT COUNT(*)                                                             AS Total,
           ISNULL(SUM(CASE WHEN u.userstatus_statusid = 'ACT' THEN 1 ELSE 0 END), 0) AS Active,
           ISNULL(SUM(CASE WHEN u.userstatus_statusid = 'INA' THEN 1 ELSE 0 END), 0) AS Inactive,
           ISNULL(SUM(CASE WHEN u.userstatus_statusid = 'BLO' THEN 1 ELSE 0 END), 0) AS Blocked,
           ISNULL(SUM(CASE WHEN u.userstatus_statusid = 'PEN' THEN 1 ELSE 0 END), 0) AS Pending,
           ISNULL(SUM(CASE WHEN s.has_session = 1 THEN 1 ELSE 0 END), 0)             AS WithActiveSession,
           ISNULL(SUM(CASE WHEN s.has_session = 1 THEN 0 ELSE 1 END), 0)             AS WithoutActiveSession
      FROM dbo.[user] u
     OUTER APPLY (SELECT TOP (1) 1 AS has_session
                    FROM dbo.usersession us
                   WHERE us.user_userid = u.userid
                     AND us.endedat IS NULL
                     AND us.expiresat > @Now) s
     WHERE u.isdeleted = 0;

    -- 2. Cajas
    SELECT c.cashid                                                          AS CashId,
           c.cashdescription                                                 AS Description,
           c.active                                                          AS IsActive,
           CAST(CASE WHEN c.currentuserid IS NULL THEN 0 ELSE 1 END AS BIT)  AS IsOpen,
           COUNT(t.turnid)                                                   AS TurnsCreated,
           ISNULL(SUM(CASE WHEN t.status = 'ATE' THEN 1 ELSE 0 END), 0)      AS TurnsAttended,
           ISNULL(SUM(CASE WHEN t.status = 'CAN' THEN 1 ELSE 0 END), 0)      AS TurnsCancelled
      FROM dbo.cash c
      LEFT JOIN dbo.turn t
        ON t.cash_cashid = c.cashid
       AND t.isdeleted = 0
       AND t.[date] >= @From
       AND t.[date] <  @To
     WHERE c.isdeleted = 0
     GROUP BY c.cashid, c.cashdescription, c.active, c.currentuserid
     ORDER BY c.cashid;

    -- 3. Cajeros
    SELECT u.userid                                                                  AS UserId,
           u.username                                                                AS Username,
           u.firstname + ' ' + u.lastname                                            AS FullName,
           COUNT(a.attentionid)                                                      AS Attentions,
           ISNULL(SUM(CASE WHEN a.attentionstatus_statusid = 2 THEN 1 ELSE 0 END), 0) AS Attended,
           ISNULL(SUM(CASE WHEN a.attentionstatus_statusid = 3 THEN 1 ELSE 0 END), 0) AS Cancelled
      FROM dbo.[user] u
      JOIN dbo.rol r ON r.rolid = u.rol_rolid
      LEFT JOIN dbo.attention a
        ON a.userid = u.userid
       AND a.isdeleted = 0
       AND a.startedat >= @From
       AND a.startedat <  @To
     WHERE u.isdeleted = 0
       AND r.code = 'CAJERO'
     GROUP BY u.userid, u.username, u.firstname, u.lastname
     ORDER BY Attentions DESC, u.username;

    -- 4. Gestores
    SELECT u.userid                                                     AS UserId,
           u.username                                                   AS Username,
           u.firstname + ' ' + u.lastname                               AS FullName,
           COUNT(t.turnid)                                              AS TurnsAssigned,
           ISNULL(SUM(CASE WHEN t.status = 'ATE' THEN 1 ELSE 0 END), 0) AS TurnsAttended
      FROM dbo.[user] u
      JOIN dbo.rol r ON r.rolid = u.rol_rolid
      LEFT JOIN dbo.turn t
        ON t.usergestorid = u.userid
       AND t.isdeleted = 0
       AND t.[date] >= @From
       AND t.[date] <  @To
     WHERE u.isdeleted = 0
       AND r.code = 'GESTOR'
     GROUP BY u.userid, u.username, u.firstname, u.lastname
     ORDER BY TurnsAssigned DESC, u.username;
END
