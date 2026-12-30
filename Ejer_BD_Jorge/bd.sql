USE estudiosdesarrollo;
SET FOREIGN_KEY_CHECKS = 0;
TRUNCATE TABLE videojuego;
TRUNCATE TABLE estudio;
SET FOREIGN_KEY_CHECKS = 1;

SELECT e.nombre, e.pais, v.titulo
FROM ESTUDIO e
JOIN VIDEOJUEGO v ON e.id = v.id_estudio
LIMIT 20;