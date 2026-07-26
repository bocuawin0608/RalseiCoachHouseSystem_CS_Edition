/* ============================================================
   Warehouse Management System - Database Script (SQL Server)
   Drops and recreates the database, then seeds fake data.
   ============================================================ */

USE master;
GO

IF DB_ID('WarehouseSystem') IS NOT NULL
BEGIN
    ALTER DATABASE WarehouseSystem SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE WarehouseSystem;
END
GO

CREATE DATABASE WarehouseSystem;
GO

USE WarehouseSystem;
GO

/* ============================================================
   1. MASTER / STATIC TABLES
   ============================================================ */

CREATE TABLE Staff (
    StaffId       INT IDENTITY(1,1) PRIMARY KEY,
    Username      VARCHAR(50)   NOT NULL UNIQUE,
    PasswordHash  VARCHAR(256)  NOT NULL,
    FullName      NVARCHAR(100) NOT NULL,
    Role          VARCHAR(20)   NOT NULL CHECK (Role IN ('Admin','Manager','Worker')),
    Phone         VARCHAR(20)   NULL,
    Email         VARCHAR(100)  NULL,
    Status        VARCHAR(20)   NOT NULL DEFAULT 'Active' CHECK (Status IN ('Active','Inactive')),
    CreatedDate   DATETIME      NOT NULL DEFAULT GETDATE()
);
GO

CREATE TABLE Partner (
    PartnerId  INT IDENTITY(1,1) PRIMARY KEY,
    Name       NVARCHAR(150) NOT NULL,
    Type       VARCHAR(20)   NOT NULL CHECK (Type IN ('Customer','Supplier')),
    Phone      VARCHAR(20)   NULL,
    Email      VARCHAR(100)  NULL,
    Address    NVARCHAR(255) NULL
);
GO

CREATE TABLE Product (
    ProductId     INT IDENTITY(1,1) PRIMARY KEY,
    SKU           VARCHAR(30)   NOT NULL UNIQUE,
    Name          NVARCHAR(150) NOT NULL,
    Unit          VARCHAR(20)   NOT NULL,
    Category      NVARCHAR(50)  NULL,
    ReorderLevel  INT           NOT NULL DEFAULT 0,
    IsActive      BIT           NOT NULL DEFAULT 1
);
GO

CREATE TABLE Location (
    LocationId   INT IDENTITY(1,1) PRIMARY KEY,
    Code         VARCHAR(20)  NOT NULL UNIQUE,
    Zone         VARCHAR(50)  NULL,
    Description  NVARCHAR(150) NULL
);
GO

/* ============================================================
   2. TRANSACTIONAL / TIME-DEPENDENT TABLES
   ============================================================ */

CREATE TABLE Orders (
    OrderId            INT IDENTITY(1,1) PRIMARY KEY,
    Type               VARCHAR(20)  NOT NULL CHECK (Type IN ('Purchase','Sales')),
    PartnerId          INT          NOT NULL FOREIGN KEY REFERENCES Partner(PartnerId),
    CreatedByStaffId   INT          NOT NULL FOREIGN KEY REFERENCES Staff(StaffId),
    OrderDate          DATETIME     NOT NULL DEFAULT GETDATE(),
    Status             VARCHAR(20)  NOT NULL DEFAULT 'Pending'
                        CHECK (Status IN ('Pending','Approved','Completed','Cancelled')),
    ApprovedByStaffId  INT          NULL FOREIGN KEY REFERENCES Staff(StaffId),
    ApprovedDate       DATETIME     NULL
);
GO

CREATE TABLE OrderDetail (
    OrderDetailId  INT IDENTITY(1,1) PRIMARY KEY,
    OrderId        INT NOT NULL FOREIGN KEY REFERENCES Orders(OrderId),
    ProductId      INT NOT NULL FOREIGN KEY REFERENCES Product(ProductId),
    Quantity       INT NOT NULL CHECK (Quantity > 0),
    UnitPrice      DECIMAL(18,2) NOT NULL DEFAULT 0
);
GO

CREATE TABLE StockTransaction (
    TransactionId    INT IDENTITY(1,1) PRIMARY KEY,
    ProductId        INT NOT NULL FOREIGN KEY REFERENCES Product(ProductId),
    LocationId       INT NOT NULL FOREIGN KEY REFERENCES Location(LocationId),
    OrderId          INT NULL FOREIGN KEY REFERENCES Orders(OrderId),
    StaffId          INT NOT NULL FOREIGN KEY REFERENCES Staff(StaffId),
    Type             VARCHAR(20) NOT NULL CHECK (Type IN ('In','Out','Transfer','Adjustment')),
    Quantity         INT NOT NULL,
    TransactionDate  DATETIME NOT NULL DEFAULT GETDATE()
);
GO

CREATE TABLE WorkAssignment (
    AssignmentId   INT IDENTITY(1,1) PRIMARY KEY,
    OrderId        INT NULL FOREIGN KEY REFERENCES Orders(OrderId),
    StaffId        INT NOT NULL FOREIGN KEY REFERENCES Staff(StaffId),
    LocationId     INT NULL FOREIGN KEY REFERENCES Location(LocationId),
    TaskType       VARCHAR(20) NOT NULL
                   CHECK (TaskType IN ('Receiving','Picking','Packing','StockCheck','Transfer')),
    AssignedDate   DATETIME NOT NULL DEFAULT GETDATE(),
    DueDate        DATETIME NULL,
    StartedDate    DATETIME NULL,
    CompletedDate  DATETIME NULL,
    Status         VARCHAR(20) NOT NULL DEFAULT 'Pending'
                   CHECK (Status IN ('Pending','InProgress','Done','Cancelled'))
);
GO

/* ============================================================
   3. FAKE DATA
   ============================================================ */

-- Staff (1 admin, 2 managers, 2 workers)
INSERT INTO Staff (Username, PasswordHash, FullName, Role, Phone, Email, Status) VALUES
('admin1',   'HASH_ADMIN1',   N'Nguyen Van A', 'Admin',   '0900000001', 'admin1@warehouse.local',   'Active'),
('manager1', 'HASH_MANAGER1', N'Tran Thi B',   'Manager', '0900000002', 'manager1@warehouse.local', 'Active'),
('manager2', 'HASH_MANAGER2', N'Le Van C',     'Manager', '0900000003', 'manager2@warehouse.local', 'Active'),
('worker1',  'HASH_WORKER1',  N'Pham Thi D',   'Worker',  '0900000004', 'worker1@warehouse.local',  'Active'),
('worker2',  'HASH_WORKER2',  N'Hoang Van E',  'Worker',  '0900000005', 'worker2@warehouse.local',  'Active');
GO

-- Partner (Customers and Suppliers, no login credentials)
INSERT INTO Partner (Name, Type, Phone, Email, Address) VALUES
(N'Minh Phat Trading Co.',     'Customer', '0911000001', 'contact@minhphat.vn',   N'12 Le Loi, District 1, HCMC'),
(N'Song Hong Retail',          'Customer', '0911000002', 'contact@songhong.vn',   N'45 Tran Phu, Hanoi'),
(N'Global Parts Supply',       'Supplier', '0922000001', 'sales@globalparts.com', N'Industrial Zone A, Binh Duong'),
(N'Viet Hung Materials',       'Supplier', '0922000002', 'sales@viethung.vn',     N'Industrial Zone B, Dong Nai'),
(N'Dong Tay Mart',             'Customer', '0911000003', 'contact@dongtaymart.vn',N'88 Nguyen Hue, HCMC'),
(N'Phu Cuong Distributors',    'Supplier', '0922000003', 'sales@phucuong.vn',     N'Industrial Zone C, Long An');
GO

-- Product
INSERT INTO Product (SKU, Name, Unit, Category, ReorderLevel) VALUES
('SKU-001', N'Steel Bolt M8',        'pcs',  N'Hardware',   200),
('SKU-002', N'Steel Nut M8',         'pcs',  N'Hardware',   200),
('SKU-003', N'Cardboard Box Small',  'pcs',  N'Packaging',  100),
('SKU-004', N'Cardboard Box Large',  'pcs',  N'Packaging',  100),
('SKU-005', N'Plastic Wrap Roll',    'roll', N'Packaging',  50),
('SKU-006', N'LED Bulb 9W',          'pcs',  N'Electrical', 150),
('SKU-007', N'Extension Cord 5m',    'pcs',  N'Electrical', 80),
('SKU-008', N'Safety Gloves',        'pair', N'Safety',     100);
GO

-- Location
INSERT INTO Location (Code, Zone, Description) VALUES
('A1-01', 'Zone A', N'Receiving dock'),
('A1-02', 'Zone A', N'Storage shelf A2'),
('B1-01', 'Zone B', N'Storage shelf B1'),
('B1-02', 'Zone B', N'Storage shelf B2'),
('C1-01', 'Zone C', N'Shipping dock');
GO

-- Orders (Purchase and Sales, mixed statuses)
INSERT INTO Orders (Type, PartnerId, CreatedByStaffId, OrderDate, Status) VALUES
('Purchase', 3, 2, DATEADD(DAY, -10, GETDATE()), 'Completed'),  -- 1: from Global Parts Supply
('Purchase', 4, 2, DATEADD(DAY, -8,  GETDATE()), 'Completed'),  -- 2: from Viet Hung Materials
('Sales',    1, 3, DATEADD(DAY, -5,  GETDATE()), 'Completed'),  -- 3: to Minh Phat Trading
('Sales',    2, 3, DATEADD(DAY, -3,  GETDATE()), 'Approved'),   -- 4: to Song Hong Retail
('Purchase', 6, 2, DATEADD(DAY, -2,  GETDATE()), 'Pending'),    -- 5: from Phu Cuong Distributors
('Sales',    5, 3, DATEADD(DAY, -1,  GETDATE()), 'Pending');    -- 6: to Dong Tay Mart
GO

-- OrderDetail
INSERT INTO OrderDetail (OrderId, ProductId, Quantity, UnitPrice) VALUES
(1, 1, 500, 1500.00),   -- PO1: Steel Bolt M8
(1, 2, 500, 1200.00),   -- PO1: Steel Nut M8
(2, 3, 300, 3000.00),   -- PO2: Cardboard Box Small
(2, 4, 200, 5000.00),   -- PO2: Cardboard Box Large
(3, 1, 100, 2500.00),   -- SO3: Steel Bolt M8
(3, 6, 50,  45000.00),  -- SO3: LED Bulb 9W
(4, 6, 30,  45000.00),  -- SO4: LED Bulb 9W
(4, 7, 20,  120000.00), -- SO4: Extension Cord 5m
(5, 5, 100, 8000.00),   -- PO5: Plastic Wrap Roll
(5, 8, 150, 15000.00),  -- PO5: Safety Gloves
(6, 2, 80,  2000.00),   -- SO6: Steel Nut M8
(6, 3, 40,  3500.00);   -- SO6: Cardboard Box Small
GO

-- StockTransaction (ledger - current stock is derived by summing these, not stored directly)
INSERT INTO StockTransaction (ProductId, LocationId, OrderId, StaffId, Type, Quantity, TransactionDate) VALUES
-- PO1 received in full
(1, 1, 1, 4, 'In',  500, DATEADD(DAY, -9, GETDATE())),
(2, 1, 1, 4, 'In',  500, DATEADD(DAY, -9, GETDATE())),
-- PO2 received in full
(3, 1, 2, 5, 'In',  300, DATEADD(DAY, -7, GETDATE())),
(4, 1, 2, 5, 'In',  200, DATEADD(DAY, -7, GETDATE())),
-- SO3 picked in full
(1, 2, 3, 4, 'Out', -100, DATEADD(DAY, -4, GETDATE())),
(6, 3, 3, 4, 'Out', -50,  DATEADD(DAY, -4, GETDATE())),
-- Internal transfer example: Safety Gloves moved from receiving dock to shipping dock
(8, 1, NULL, 4, 'Transfer', -50, DATEADD(DAY, -1, GETDATE())),
(8, 5, NULL, 4, 'Transfer',  50, DATEADD(DAY, -1, GETDATE())),
-- Stock check found a shrinkage on Extension Cord, adjusted down
(7, 4, NULL, 5, 'Adjustment', -5, DATEADD(DAY, -2, GETDATE()));
GO

-- WorkAssignment (covers all statuses and task types)
INSERT INTO WorkAssignment (OrderId, StaffId, LocationId, TaskType, AssignedDate, DueDate, StartedDate, CompletedDate, Status) VALUES
(1,    4, 1, 'Receiving',  DATEADD(DAY, -10, GETDATE()), DATEADD(DAY, -9, GETDATE()), DATEADD(DAY, -9, GETDATE()), DATEADD(DAY, -9, GETDATE()), 'Done'),
(2,    5, 1, 'Receiving',  DATEADD(DAY, -8,  GETDATE()), DATEADD(DAY, -7, GETDATE()), DATEADD(DAY, -7, GETDATE()), DATEADD(DAY, -7, GETDATE()), 'Done'),
(3,    4, 2, 'Picking',    DATEADD(DAY, -5,  GETDATE()), DATEADD(DAY, -4, GETDATE()), DATEADD(DAY, -4, GETDATE()), DATEADD(DAY, -4, GETDATE()), 'Done'),
(4,    5, 3, 'Picking',    DATEADD(DAY, -3,  GETDATE()), DATEADD(DAY, -2, GETDATE()), DATEADD(DAY, -2, GETDATE()), NULL,                        'InProgress'),
(5,    4, 1, 'Receiving',  DATEADD(DAY, -2,  GETDATE()), DATEADD(DAY, -1, GETDATE()), NULL,                        NULL,                        'Pending'),
(6,    5, 4, 'Picking',    DATEADD(DAY, -1,  GETDATE()), DATEADD(DAY, 1,  GETDATE()), NULL,                        NULL,                        'Pending'),
(NULL, 5, 4, 'StockCheck', DATEADD(DAY, -2,  GETDATE()), DATEADD(DAY, -2, GETDATE()), DATEADD(DAY, -2, GETDATE()), DATEADD(DAY, -2, GETDATE()), 'Done');
GO

/* ============================================================
   4. QUICK CHECK: current stock per product/location
   (this is the query your LINQ Sum()/GroupBy() should mirror)
   ============================================================ */
-- SELECT p.Name, l.Code, SUM(st.Quantity) AS CurrentStock
-- FROM StockTransaction st
-- JOIN Product p ON p.ProductId = st.ProductId
-- JOIN Location l ON l.LocationId = st.LocationId
-- GROUP BY p.Name, l.Code
-- ORDER BY p.Name;