-- Seeds the Admin / SuperAdmin roles (matches Migrations/20250121164311_FinalRoles.cs)
IF NOT EXISTS (SELECT 1 FROM [AspNetRoles] WHERE [Name] = 'Admin')
INSERT INTO [AspNetRoles] ([Id], [ConcurrencyStamp], [Name], [NormalizedName])
VALUES ('0505aa16-eef8-4f47-b741-1f55c6db11a1', NULL, 'Admin', 'Admin');

IF NOT EXISTS (SELECT 1 FROM [AspNetRoles] WHERE [Name] = 'SuperAdmin')
INSERT INTO [AspNetRoles] ([Id], [ConcurrencyStamp], [Name], [NormalizedName])
VALUES ('6fc66c9d-6279-41f8-b7d1-6d9a8760accc', NULL, 'SuperAdmin', 'SuperAdmin');
