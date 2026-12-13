-- TiendaLatam · SQL Server
-- Crea la base y las 9 tablas en el orden de capas (primero las que no dependen de nadie).

IF DB_ID(N'TiendaLatam') IS NULL
    CREATE DATABASE TiendaLatam;
GO
USE TiendaLatam;
GO

-- Borrar en orden inverso (por las FK) para poder re-ejecutar el script
DROP TABLE IF EXISTS DetallePedidos, Pedidos, Productos, Clientes, Empleados, Sucursales, TiposCliente, Categorias, Paises;
GO

-- ===== Capa 1: catálogos =====
CREATE TABLE Paises (
    PaisID      INT IDENTITY(1,1) PRIMARY KEY,
    CodigoPais  CHAR(2)       NOT NULL UNIQUE,
    NombrePais  NVARCHAR(60)  NOT NULL,
    Continente  NVARCHAR(40)  NOT NULL
);

CREATE TABLE Categorias (
    CategoriaID     INT IDENTITY(1,1) PRIMARY KEY,
    NombreCategoria NVARCHAR(60)  NOT NULL,
    Descripcion     NVARCHAR(255) NULL
);

CREATE TABLE TiposCliente (
    TipoClienteID INT IDENTITY(1,1) PRIMARY KEY,
    NombreTipo    NVARCHAR(30)  NOT NULL,
    Descripcion   NVARCHAR(255) NULL
);

-- ===== Capa 2: operación =====
CREATE TABLE Sucursales (
    SucursalID        INT IDENTITY(1,1) PRIMARY KEY,
    NombreSucursal    NVARCHAR(100) NOT NULL,
    Ciudad            NVARCHAR(60)  NOT NULL,
    PaisID            INT           NOT NULL REFERENCES Paises(PaisID),
    DireccionCompleta NVARCHAR(200) NOT NULL,
    Activo            BIT           NOT NULL DEFAULT 1
);

CREATE TABLE Empleados (
    EmpleadoID   INT IDENTITY(1,1) PRIMARY KEY,
    Nombre       NVARCHAR(60)  NOT NULL,
    Apellido     NVARCHAR(60)  NOT NULL,
    Email        NVARCHAR(120) NOT NULL UNIQUE,
    SucursalID   INT           NOT NULL REFERENCES Sucursales(SucursalID),
    FechaIngreso DATE          NOT NULL,
    Cargo        NVARCHAR(60)  NOT NULL,
    Activo       BIT           NOT NULL DEFAULT 1
);

CREATE TABLE Clientes (
    ClienteID     INT IDENTITY(1,1) PRIMARY KEY,
    Nombre        NVARCHAR(60)  NOT NULL,
    Apellido      NVARCHAR(60)  NOT NULL,
    Email         NVARCHAR(120) NOT NULL UNIQUE,
    Telefono      VARCHAR(20)   NULL,            -- opcional
    PaisID        INT           NOT NULL REFERENCES Paises(PaisID),
    Ciudad        NVARCHAR(60)  NOT NULL,
    TipoClienteID INT           NOT NULL REFERENCES TiposCliente(TipoClienteID),
    FechaRegistro DATE          NOT NULL,
    Activo        BIT           NOT NULL DEFAULT 1
);

CREATE TABLE Productos (
    ProductoID     INT IDENTITY(1,1) PRIMARY KEY,
    CodigoProducto VARCHAR(20)    NOT NULL UNIQUE,
    NombreProducto NVARCHAR(120)  NOT NULL,
    CategoriaID    INT            NOT NULL REFERENCES Categorias(CategoriaID),
    Precio         DECIMAL(10,2)  NOT NULL CHECK (Precio >= 0),   -- precio de HOY
    Stock          INT            NOT NULL CHECK (Stock >= 0),
    Descripcion    NVARCHAR(MAX)  NULL,
    Activo         BIT            NOT NULL DEFAULT 1
);

-- ===== Capa 3: ventas =====
CREATE TABLE Pedidos (
    PedidoID    INT IDENTITY(1,1) PRIMARY KEY,
    ClienteID   INT           NOT NULL REFERENCES Clientes(ClienteID),
    SucursalID  INT           NOT NULL REFERENCES Sucursales(SucursalID),
    EmpleadoID  INT           NOT NULL REFERENCES Empleados(EmpleadoID),
    FechaPedido DATETIME2(0)  NOT NULL,
    Estado      NVARCHAR(20)  NOT NULL,
    Total       DECIMAL(12,2) NOT NULL,
    Notas       NVARCHAR(MAX) NULL
);

-- ===== Capa 4: tabla intermedia N:M =====
CREATE TABLE DetallePedidos (
    DetalleID      INT IDENTITY(1,1) PRIMARY KEY,
    PedidoID       INT           NOT NULL REFERENCES Pedidos(PedidoID),
    ProductoID     INT           NOT NULL REFERENCES Productos(ProductoID),
    Cantidad       INT           NOT NULL CHECK (Cantidad > 0),
    PrecioUnitario DECIMAL(10,2) NOT NULL,          -- precio al MOMENTO de la venta
    CONSTRAINT UQ_Detalle_Pedido_Producto UNIQUE (PedidoID, ProductoID)
);
GO
