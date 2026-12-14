-- ============================================================
-- worldbank-monitor: esquema de monitoreo
-- Se ejecuta sobre la misma base del P1 (worldbank_elt o defaultdb).
-- NO toca las tablas del P1: corridas_auditoria, paises, etc.
-- ============================================================

-- Reglas de monitoreo configurables
CREATE TABLE IF NOT EXISTS reglas_monitor (
    id              INT AUTO_INCREMENT PRIMARY KEY,
    codigo          VARCHAR(40) NOT NULL UNIQUE,   -- FALLA_RUN, DURACION_ANOMALA...
    nombre          VARCHAR(120) NOT NULL,
    descripcion     VARCHAR(255) NULL,
    tipo            VARCHAR(20) NOT NULL,          -- FALLA, DURACION, NULOS, FRESCURA, VOLUMEN
    umbral          DECIMAL(10,2) NOT NULL,        -- % o factor, según el tipo
    activa          TINYINT(1) NOT NULL DEFAULT 1,
    creada_en       DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    INDEX idx_reglas_activa (activa)
) ENGINE=InnoDB;

-- Alertas generadas por el Worker al evaluar reglas
CREATE TABLE IF NOT EXISTS alertas (
    id              BIGINT AUTO_INCREMENT PRIMARY KEY,
    regla_id        INT NOT NULL,
    corrida_id      BIGINT NULL,                   -- puede ser NULL (alertas de frescura global)
    nivel           VARCHAR(10) NOT NULL,          -- INFO, WARN, CRITICA
    mensaje         VARCHAR(500) NOT NULL,
    resuelta        TINYINT(1) NOT NULL DEFAULT 0,
    creada_en       DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    resuelta_en     DATETIME NULL,
    INDEX idx_alertas_activas (resuelta, creada_en),
    INDEX idx_alertas_regla (regla_id),
    CONSTRAINT fk_alertas_regla FOREIGN KEY (regla_id) REFERENCES reglas_monitor (id)
) ENGINE=InnoDB;

-- Semilla de reglas
INSERT INTO reglas_monitor (codigo, nombre, descripcion, tipo, umbral) VALUES
('FALLA_RUN',       'Corrida fallida',                'Cualquier corrida con estado FALLIDA',                     'FALLA',    0),
('DURACION_ANOMALA','Duración anómala',               'Duración de la última corrida mayor al umbral × media de las 10 anteriores', 'DURACION', 2.0),
('NULOS_ALTOS',     'Porcentaje de nulos alto',       'Porcentaje de filas con nulos supera el umbral configurado',                'NULOS',    5.0),
('SIN_CORRIDAS',    'Pipeline sin actividad',         'No hay ninguna corrida en las últimas N horas',            'FRESCURA', 48),
('VOLUMEN_BAJO',    'Volumen de carga bajo',          'Filas cargadas menores al umbral × media de las 10 anteriores', 'VOLUMEN',  0.5)
ON DUPLICATE KEY UPDATE nombre = VALUES(nombre);
