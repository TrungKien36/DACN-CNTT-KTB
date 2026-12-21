SET NOCOUNT ON;
SELECT DISTINCT
    CASE WHEN ip_address = '0.0.0.0' THEN '127.0.0.1' ELSE ip_address END
    + ':' + CONVERT(varchar(5), port) AS TcpEndpoint
FROM sys.dm_tcp_listener_states
WHERE [type] = 0 AND [state] = 0 AND is_ipv4 = 1;
