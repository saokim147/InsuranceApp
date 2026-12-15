CREATE TABLE [AspNetRoles] (
    [Id] nvarchar(450) NOT NULL,
    [Name] nvarchar(256) NULL,
    [NormalizedName] nvarchar(256) NULL,
    [ConcurrencyStamp] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetRoles] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [AspNetUsers] (
    [Id] nvarchar(450) NOT NULL,
    [UserName] nvarchar(256) NULL,
    [NormalizedUserName] nvarchar(256) NULL,
    [Email] nvarchar(256) NULL,
    [NormalizedEmail] nvarchar(256) NULL,
    [EmailConfirmed] bit NOT NULL,
    [PasswordHash] nvarchar(max) NULL,
    [SecurityStamp] nvarchar(max) NULL,
    [ConcurrencyStamp] nvarchar(max) NULL,
    [PhoneNumber] nvarchar(max) NULL,
    [PhoneNumberConfirmed] bit NOT NULL,
    [TwoFactorEnabled] bit NOT NULL,
    [LockoutEnd] datetimeoffset NULL,
    [LockoutEnabled] bit NOT NULL,
    [AccessFailedCount] int NOT NULL,
    CONSTRAINT [PK_AspNetUsers] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [Cities] (
    [CITY_ID] int NOT NULL IDENTITY,
    [CITY_NAME] nvarchar(255) NULL,
    [CITY_NAME_EN] nvarchar(255) NULL,
    CONSTRAINT [PK_CITIES] PRIMARY KEY ([CITY_ID])
);
GO


CREATE TABLE [AspNetRoleClaims] (
    [Id] int NOT NULL IDENTITY,
    [RoleId] nvarchar(450) NOT NULL,
    [ClaimType] nvarchar(max) NULL,
    [ClaimValue] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetRoleClaims] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AspNetRoleClaims_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE
);
GO


CREATE TABLE [AspNetUserClaims] (
    [Id] int NOT NULL IDENTITY,
    [UserId] nvarchar(450) NOT NULL,
    [ClaimType] nvarchar(max) NULL,
    [ClaimValue] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetUserClaims] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);
GO


CREATE TABLE [AspNetUserLogins] (
    [LoginProvider] nvarchar(450) NOT NULL,
    [ProviderKey] nvarchar(450) NOT NULL,
    [ProviderDisplayName] nvarchar(max) NULL,
    [UserId] nvarchar(450) NOT NULL,
    CONSTRAINT [PK_AspNetUserLogins] PRIMARY KEY ([LoginProvider], [ProviderKey]),
    CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);
GO


CREATE TABLE [AspNetUserRoles] (
    [UserId] nvarchar(450) NOT NULL,
    [RoleId] nvarchar(450) NOT NULL,
    CONSTRAINT [PK_AspNetUserRoles] PRIMARY KEY ([UserId], [RoleId]),
    CONSTRAINT [FK_AspNetUserRoles_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);
GO


CREATE TABLE [AspNetUserTokens] (
    [UserId] nvarchar(450) NOT NULL,
    [LoginProvider] nvarchar(450) NOT NULL,
    [Name] nvarchar(450) NOT NULL,
    [Value] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY ([UserId], [LoginProvider], [Name]),
    CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);
GO


CREATE TABLE [Districts] (
    [DISTRICT_ID] int NOT NULL IDENTITY,
    [DISTRICT_NAME] nvarchar(255) NULL,
    [DISTRICT_NAME_EN] nvarchar(255) NULL,
    [CITY_ID] int NULL,
    CONSTRAINT [PK_DISTRICTS] PRIMARY KEY ([DISTRICT_ID]),
    CONSTRAINT [FK_CITIES_DISTRICTS] FOREIGN KEY ([CITY_ID]) REFERENCES [Cities] ([CITY_ID])
);
GO


CREATE TABLE [Wards] (
    [WARD_ID] int NOT NULL IDENTITY,
    [WARD_NAME] nvarchar(255) NULL,
    [WARD_NAME_EN] nvarchar(255) NULL,
    [DISTRICT_ID] int NULL,
    CONSTRAINT [PK_WARDS] PRIMARY KEY ([WARD_ID]),
    CONSTRAINT [FK_WARDS_DISTRICTS] FOREIGN KEY ([DISTRICT_ID]) REFERENCES [Districts] ([DISTRICT_ID])
);
GO


CREATE TABLE [Hospitals] (
    [HOSPITAL_ID] int NOT NULL IDENTITY,
    [HOSPITAL_NAME] nvarchar(100) NOT NULL,
    [HOSPITAL_ADDRESS] nvarchar(150) NOT NULL,
    [PHONE_NUMBER] nvarchar(100) NULL,
    [BILLING_TIME] nvarchar(100) NULL,
    [INSURANCE_AND_DIRECT_BILLING] nvarchar(100) NULL,
    [NOTE] nvarchar(550) NULL,
    [CITY_ID] int NULL,
    [DISTRICT_ID] int NULL,
    [WARD_ID] int NULL,
    [LATITUDE] float NULL,
    [LONGITUDE] float NULL,
    [IS_BLACK_LIST] bit NULL,
    [HOSPITAL_NAME_EN] varchar(100) NULL,
    [HOSPITAL_ADDRESS_EN] varchar(150) NULL,
    [BILLING_TIME_EN] varchar(100) NULL,
    [INSURANCE_AND_DIRECT_BILLING_EN] varchar(100) NULL,
    [NOTE_EN] nvarchar(750) NULL,
    [IN_PATIENT] bit NULL,
    [OUT_PATIENT] bit NULL,
    [DENTAL] bit NULL,
    [IS_PUBLIC_HOSPITAL] bit NULL,
    CONSTRAINT [PK__Hospital__AAE76088313D7A41] PRIMARY KEY ([HOSPITAL_ID]),
    CONSTRAINT [FK_HOSPITALS_CITIES] FOREIGN KEY ([CITY_ID]) REFERENCES [Cities] ([CITY_ID]),
    CONSTRAINT [FK_HOSPITALS_DISTRICTS] FOREIGN KEY ([DISTRICT_ID]) REFERENCES [Districts] ([DISTRICT_ID]),
    CONSTRAINT [FK_HOSPITALS_WARDS] FOREIGN KEY ([WARD_ID]) REFERENCES [Wards] ([WARD_ID])
);
GO


CREATE INDEX [IX_AspNetRoleClaims_RoleId] ON [AspNetRoleClaims] ([RoleId]);
GO


CREATE UNIQUE INDEX [RoleNameIndex] ON [AspNetRoles] ([NormalizedName]) WHERE [NormalizedName] IS NOT NULL;
GO


CREATE INDEX [IX_AspNetUserClaims_UserId] ON [AspNetUserClaims] ([UserId]);
GO


CREATE INDEX [IX_AspNetUserLogins_UserId] ON [AspNetUserLogins] ([UserId]);
GO


CREATE INDEX [IX_AspNetUserRoles_RoleId] ON [AspNetUserRoles] ([RoleId]);
GO


CREATE INDEX [EmailIndex] ON [AspNetUsers] ([NormalizedEmail]);
GO


CREATE UNIQUE INDEX [UserNameIndex] ON [AspNetUsers] ([NormalizedUserName]) WHERE [NormalizedUserName] IS NOT NULL;
GO


CREATE INDEX [idx_districts_cities] ON [Districts] ([CITY_ID]);
GO


CREATE INDEX [IX_Hospitals_CITY_ID] ON [Hospitals] ([CITY_ID]);
GO


CREATE INDEX [IX_Hospitals_DISTRICT_ID] ON [Hospitals] ([DISTRICT_ID]);
GO


CREATE INDEX [IX_Hospitals_WARD_ID] ON [Hospitals] ([WARD_ID]);
GO


CREATE INDEX [idx_wards_districts] ON [Wards] ([DISTRICT_ID]);
GO



