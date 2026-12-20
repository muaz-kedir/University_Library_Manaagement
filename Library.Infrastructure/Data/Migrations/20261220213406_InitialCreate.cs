using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Library.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "public");

            migrationBuilder.CreateTable(
                name: "Authors",
                schema: "public",
                columns: table => new
                {
                    AuthorId = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    FullName = table.Column<string>(type: "varchar(150)", maxLength: 150, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Authors", x => x.AuthorId);
                });

            migrationBuilder.CreateTable(
                name: "MemberCategories",
                schema: "public",
                columns: table => new
                {
                    MemberCategoryId = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    CategoryName = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false),
                    IdType = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false),
                    MaxLoans = table.Column<int>(type: "integer", nullable: false),
                    LoanDurationDays = table.Column<int>(type: "integer", nullable: false),
                    MaxRenewals = table.Column<int>(type: "integer", nullable: false),
                    RenewalAllowed = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MemberCategories", x => x.MemberCategoryId);
                    table.CheckConstraint("CK_MemberCategories_IdType", "\"IdType\" IN ('University', 'National')");
                    table.CheckConstraint("CK_MemberCategories_LoanDurationDays", "\"LoanDurationDays\" >= 1");
                    table.CheckConstraint("CK_MemberCategories_MaxLoans", "\"MaxLoans\" >= 1");
                    table.CheckConstraint("CK_MemberCategories_MaxRenewals", "\"MaxRenewals\" >= 0");
                });

            migrationBuilder.CreateTable(
                name: "ResourceTypes",
                schema: "public",
                columns: table => new
                {
                    ResourceTypeId = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TypeName = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ResourceTypes", x => x.ResourceTypeId);
                });

            migrationBuilder.CreateTable(
                name: "Roles",
                schema: "public",
                columns: table => new
                {
                    RoleId = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    RoleName = table.Column<string>(type: "varchar(30)", maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Roles", x => x.RoleId);
                    table.CheckConstraint("CK_Roles_RoleName", "\"RoleName\" IN ('Manager', 'Assistant')");
                });

            migrationBuilder.CreateTable(
                name: "SubjectCategories",
                schema: "public",
                columns: table => new
                {
                    SubjectCategoryId = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SubjectName = table.Column<string>(type: "varchar(80)", maxLength: 80, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SubjectCategories", x => x.SubjectCategoryId);
                });

            migrationBuilder.CreateTable(
                name: "Members",
                schema: "public",
                columns: table => new
                {
                    MemberId = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdType = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false),
                    IdNumber = table.Column<string>(type: "varchar(30)", maxLength: 30, nullable: false),
                    FullName = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false),
                    MemberCategoryId = table.Column<int>(type: "integer", nullable: false),
                    Email = table.Column<string>(type: "varchar(150)", maxLength: 150, nullable: false),
                    Phone = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false),
                    Status = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false, defaultValue: "Active"),
                    RegisteredAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Members", x => x.MemberId);
                    table.CheckConstraint("CK_Members_IdType", "\"IdType\" IN ('University', 'National')");
                    table.CheckConstraint("CK_Members_Status", "\"Status\" IN ('Active', 'Suspended', 'Inactive')");
                    table.ForeignKey(
                        name: "FK_Members_MemberCategories",
                        column: x => x.MemberCategoryId,
                        principalSchema: "public",
                        principalTable: "MemberCategories",
                        principalColumn: "MemberCategoryId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StaffUsers",
                schema: "public",
                columns: table => new
                {
                    StaffId = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    FullName = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false),
                    Username = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false),
                    Email = table.Column<string>(type: "varchar(150)", maxLength: 150, nullable: false),
                    PasswordHash = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: false),
                    RoleId = table.Column<int>(type: "integer", nullable: false),
                    AccountStatus = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false, defaultValue: "Active"),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StaffUsers", x => x.StaffId);
                    table.CheckConstraint("CK_StaffUsers_AccountStatus", "\"AccountStatus\" IN ('Active', 'Inactive')");
                    table.ForeignKey(
                        name: "FK_StaffUsers_Roles",
                        column: x => x.RoleId,
                        principalSchema: "public",
                        principalTable: "Roles",
                        principalColumn: "RoleId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Resources",
                schema: "public",
                columns: table => new
                {
                    ResourceId = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Title = table.Column<string>(type: "varchar(250)", maxLength: 250, nullable: false),
                    ResourceTypeId = table.Column<int>(type: "integer", nullable: false),
                    SubjectCategoryId = table.Column<int>(type: "integer", nullable: false),
                    PublicationYear = table.Column<int>(type: "integer", nullable: false),
                    Publisher = table.Column<string>(type: "varchar(150)", maxLength: 150, nullable: true),
                    IsbnIssn = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: true),
                    ShelfLocation = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: true),
                    CoverImagePath = table.Column<string>(type: "varchar(260)", maxLength: 260, nullable: true),
                    Status = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false, defaultValue: "Active"),
                    ArchivedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Resources", x => x.ResourceId);
                    table.CheckConstraint("CK_Resources_ArchivedAt", "\"Status\" <> 'Archived' OR \"ArchivedAt\" IS NOT NULL");
                    table.CheckConstraint("CK_Resources_PublicationYear", "\"PublicationYear\" BETWEEN 1000 AND 9999");
                    table.CheckConstraint("CK_Resources_Status", "\"Status\" IN ('Active', 'Archived')");
                    table.ForeignKey(
                        name: "FK_Resources_ResourceTypes",
                        column: x => x.ResourceTypeId,
                        principalSchema: "public",
                        principalTable: "ResourceTypes",
                        principalColumn: "ResourceTypeId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Resources_SubjectCategories",
                        column: x => x.SubjectCategoryId,
                        principalSchema: "public",
                        principalTable: "SubjectCategories",
                        principalColumn: "SubjectCategoryId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LibrarySettings",
                schema: "public",
                columns: table => new
                {
                    SettingId = table.Column<int>(type: "integer", nullable: false),
                    CollectionPeriodHours = table.Column<int>(type: "integer", nullable: false, defaultValue: 24),
                    UpdatedBy = table.Column<int>(type: "integer", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LibrarySettings", x => x.SettingId);
                    table.CheckConstraint("CK_LibrarySettings_CollectionPeriodHours", "\"CollectionPeriodHours\" >= 1");
                    table.CheckConstraint("CK_LibrarySettings_SettingId", "\"SettingId\" = 1");
                    table.ForeignKey(
                        name: "FK_LibrarySettings_StaffUsers",
                        column: x => x.UpdatedBy,
                        principalSchema: "public",
                        principalTable: "StaffUsers",
                        principalColumn: "StaffId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Loans",
                schema: "public",
                columns: table => new
                {
                    LoanId = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MemberId = table.Column<int>(type: "integer", nullable: false),
                    CheckedOutBy = table.Column<int>(type: "integer", nullable: false),
                    CheckoutAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Loans", x => x.LoanId);
                    table.ForeignKey(
                        name: "FK_Loans_Members",
                        column: x => x.MemberId,
                        principalSchema: "public",
                        principalTable: "Members",
                        principalColumn: "MemberId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Loans_StaffUsers",
                        column: x => x.CheckedOutBy,
                        principalSchema: "public",
                        principalTable: "StaffUsers",
                        principalColumn: "StaffId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MemberStatusHistory",
                schema: "public",
                columns: table => new
                {
                    HistoryId = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MemberId = table.Column<int>(type: "integer", nullable: false),
                    OldStatus = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false),
                    NewStatus = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false),
                    Reason = table.Column<string>(type: "varchar(300)", maxLength: 300, nullable: false),
                    ChangedBy = table.Column<int>(type: "integer", nullable: false),
                    ChangedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MemberStatusHistory", x => x.HistoryId);
                    table.CheckConstraint("CK_MemberStatusHistory_Changed", "\"NewStatus\" <> \"OldStatus\"");
                    table.CheckConstraint("CK_MemberStatusHistory_NewStatus", "\"NewStatus\" IN ('Active', 'Suspended', 'Inactive')");
                    table.CheckConstraint("CK_MemberStatusHistory_OldStatus", "\"OldStatus\" IN ('Active', 'Suspended', 'Inactive')");
                    table.ForeignKey(
                        name: "FK_MemberStatusHistory_Members",
                        column: x => x.MemberId,
                        principalSchema: "public",
                        principalTable: "Members",
                        principalColumn: "MemberId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MemberStatusHistory_StaffUsers",
                        column: x => x.ChangedBy,
                        principalSchema: "public",
                        principalTable: "StaffUsers",
                        principalColumn: "StaffId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Copies",
                schema: "public",
                columns: table => new
                {
                    CopyId = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ResourceId = table.Column<int>(type: "integer", nullable: false),
                    Barcode = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: true),
                    Status = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false, defaultValue: "Available"),
                    Notes = table.Column<string>(type: "varchar(300)", maxLength: 300, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Copies", x => x.CopyId);
                    table.CheckConstraint("CK_Copies_Status", "\"Status\" IN ('Available', 'Borrowed', 'Reserved', 'Damaged', 'Lost', 'Archived')");
                    table.ForeignKey(
                        name: "FK_Copies_Resources",
                        column: x => x.ResourceId,
                        principalSchema: "public",
                        principalTable: "Resources",
                        principalColumn: "ResourceId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ResourceAuthors",
                schema: "public",
                columns: table => new
                {
                    ResourceAuthorId = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ResourceId = table.Column<int>(type: "integer", nullable: false),
                    AuthorId = table.Column<int>(type: "integer", nullable: false),
                    AuthorOrder = table.Column<byte>(type: "smallint", nullable: false, defaultValue: (byte)1)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ResourceAuthors", x => x.ResourceAuthorId);
                    table.CheckConstraint("CK_ResourceAuthors_AuthorOrder", "\"AuthorOrder\" BETWEEN 0 AND 255");
                    table.ForeignKey(
                        name: "FK_ResourceAuthors_Authors",
                        column: x => x.AuthorId,
                        principalSchema: "public",
                        principalTable: "Authors",
                        principalColumn: "AuthorId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ResourceAuthors_Resources",
                        column: x => x.ResourceId,
                        principalSchema: "public",
                        principalTable: "Resources",
                        principalColumn: "ResourceId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CopyResolutions",
                schema: "public",
                columns: table => new
                {
                    ResolutionId = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    CopyId = table.Column<int>(type: "integer", nullable: false),
                    CopyStatusBefore = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false),
                    Decision = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false),
                    Reason = table.Column<string>(type: "varchar(300)", maxLength: 300, nullable: false),
                    ReplacementCopyId = table.Column<int>(type: "integer", nullable: true),
                    ResolvedBy = table.Column<int>(type: "integer", nullable: false),
                    ResolvedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CopyResolutions", x => x.ResolutionId);
                    table.CheckConstraint("CK_CopyResolutions_CopyStatusBefore", "\"CopyStatusBefore\" IN ('Damaged', 'Lost')");
                    table.CheckConstraint("CK_CopyResolutions_Decision", "\"Decision\" IN ('Repair', 'Replace', 'Write-off')");
                    table.CheckConstraint("CK_CopyResolutions_RepairOnlyDamaged", "\"Decision\" <> 'Repair' OR \"CopyStatusBefore\" = 'Damaged'");
                    table.CheckConstraint("CK_CopyResolutions_ReplacementCopy", "(\"Decision\" = 'Replace' AND \"ReplacementCopyId\" IS NOT NULL) OR (\"Decision\" <> 'Replace' AND \"ReplacementCopyId\" IS NULL)");
                    table.CheckConstraint("CK_CopyResolutions_ReplaceOnlyLost", "\"Decision\" <> 'Replace' OR \"CopyStatusBefore\" = 'Lost'");
                    table.ForeignKey(
                        name: "FK_CopyResolutions_Copies",
                        column: x => x.CopyId,
                        principalSchema: "public",
                        principalTable: "Copies",
                        principalColumn: "CopyId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CopyResolutions_ReplacementCopies",
                        column: x => x.ReplacementCopyId,
                        principalSchema: "public",
                        principalTable: "Copies",
                        principalColumn: "CopyId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CopyResolutions_StaffUsers",
                        column: x => x.ResolvedBy,
                        principalSchema: "public",
                        principalTable: "StaffUsers",
                        principalColumn: "StaffId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LoanItems",
                schema: "public",
                columns: table => new
                {
                    LoanItemId = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    LoanId = table.Column<int>(type: "integer", nullable: false),
                    CopyId = table.Column<int>(type: "integer", nullable: false),
                    DueDate = table.Column<DateOnly>(type: "date", nullable: false),
                    RenewalCount = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    Status = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false, defaultValue: "Active"),
                    ReturnedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    OverdueDays = table.Column<int>(type: "integer", nullable: true),
                    ReturnCondition = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: true),
                    ReturnNote = table.Column<string>(type: "varchar(300)", maxLength: 300, nullable: true),
                    ReturnedBy = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LoanItems", x => x.LoanItemId);
                    table.CheckConstraint("CK_LoanItems_ClosedConsistency", "(\"Status\" = 'Closed' AND \"ReturnedAt\" IS NOT NULL AND \"ReturnCondition\" IS NOT NULL AND \"OverdueDays\" IS NOT NULL) OR (\"Status\" <> 'Closed' AND \"ReturnedAt\" IS NULL AND \"ReturnCondition\" IS NULL AND \"OverdueDays\" IS NULL)");
                    table.CheckConstraint("CK_LoanItems_OverdueDays", "\"OverdueDays\" IS NULL OR \"OverdueDays\" >= 0");
                    table.CheckConstraint("CK_LoanItems_RenewalCount", "\"RenewalCount\" >= 0");
                    table.CheckConstraint("CK_LoanItems_ReturnCondition", "\"ReturnCondition\" IS NULL OR \"ReturnCondition\" IN ('Good', 'Damaged', 'Lost/Missing')");
                    table.CheckConstraint("CK_LoanItems_ReturnNote", "\"ReturnCondition\" IS NULL OR \"ReturnCondition\" = 'Good' OR \"ReturnNote\" IS NOT NULL");
                    table.CheckConstraint("CK_LoanItems_Status", "\"Status\" IN ('Active', 'Overdue', 'Closed')");
                    table.ForeignKey(
                        name: "FK_LoanItems_Copies",
                        column: x => x.CopyId,
                        principalSchema: "public",
                        principalTable: "Copies",
                        principalColumn: "CopyId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LoanItems_Loans",
                        column: x => x.LoanId,
                        principalSchema: "public",
                        principalTable: "Loans",
                        principalColumn: "LoanId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LoanItems_StaffUsers",
                        column: x => x.ReturnedBy,
                        principalSchema: "public",
                        principalTable: "StaffUsers",
                        principalColumn: "StaffId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RenewalRequests",
                schema: "public",
                columns: table => new
                {
                    RenewalId = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    LoanItemId = table.Column<int>(type: "integer", nullable: false),
                    RequestedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    Decision = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false),
                    RejectionReason = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: true),
                    OldDueDate = table.Column<DateOnly>(type: "date", nullable: false),
                    NewDueDate = table.Column<DateOnly>(type: "date", nullable: true),
                    ProcessedBy = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RenewalRequests", x => x.RenewalId);
                    table.CheckConstraint("CK_RenewalRequests_Decision", "\"Decision\" IN ('Approved', 'Rejected')");
                    table.CheckConstraint("CK_RenewalRequests_NewDueDate", "\"Decision\" <> 'Approved' OR \"NewDueDate\" IS NOT NULL");
                    table.CheckConstraint("CK_RenewalRequests_RejectionReason", "\"Decision\" <> 'Rejected' OR \"RejectionReason\" IS NOT NULL");
                    table.ForeignKey(
                        name: "FK_RenewalRequests_LoanItems",
                        column: x => x.LoanItemId,
                        principalSchema: "public",
                        principalTable: "LoanItems",
                        principalColumn: "LoanItemId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RenewalRequests_StaffUsers",
                        column: x => x.ProcessedBy,
                        principalSchema: "public",
                        principalTable: "StaffUsers",
                        principalColumn: "StaffId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Reservations",
                schema: "public",
                columns: table => new
                {
                    ReservationId = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ResourceId = table.Column<int>(type: "integer", nullable: false),
                    MemberId = table.Column<int>(type: "integer", nullable: false),
                    CreatedBy = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    Status = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false, defaultValue: "Waiting"),
                    AllocatedCopyId = table.Column<int>(type: "integer", nullable: true),
                    AllocatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CollectionDeadline = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LoanItemId = table.Column<int>(type: "integer", nullable: true),
                    CancelReason = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: true),
                    ClosedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Reservations", x => x.ReservationId);
                    table.CheckConstraint("CK_Reservations_DeadlineAfterAlloc", "\"CollectionDeadline\" IS NULL OR (\"AllocatedAt\" IS NOT NULL AND \"CollectionDeadline\" > \"AllocatedAt\")");
                    table.CheckConstraint("CK_Reservations_Status", "\"Status\" IN ('Waiting', 'Allocated', 'Collected', 'Expired', 'Cancelled')");
                    table.CheckConstraint("CK_Reservations_StatusConsistency", "(\"Status\" = 'Waiting' AND \"AllocatedCopyId\" IS NULL AND \"AllocatedAt\" IS NULL AND \"CollectionDeadline\" IS NULL AND \"LoanItemId\" IS NULL AND \"ClosedAt\" IS NULL AND \"CancelReason\" IS NULL) OR (\"Status\" = 'Allocated' AND \"AllocatedCopyId\" IS NOT NULL AND \"AllocatedAt\" IS NOT NULL AND \"CollectionDeadline\" IS NOT NULL AND \"LoanItemId\" IS NULL AND \"ClosedAt\" IS NULL AND \"CancelReason\" IS NULL) OR (\"Status\" = 'Collected' AND \"LoanItemId\" IS NOT NULL AND \"ClosedAt\" IS NOT NULL AND \"CancelReason\" IS NULL) OR (\"Status\" = 'Expired' AND \"LoanItemId\" IS NULL AND \"ClosedAt\" IS NOT NULL AND \"CancelReason\" IS NULL) OR (\"Status\" = 'Cancelled' AND \"LoanItemId\" IS NULL AND \"ClosedAt\" IS NOT NULL AND \"CancelReason\" IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_Reservations_Copies",
                        column: x => x.AllocatedCopyId,
                        principalSchema: "public",
                        principalTable: "Copies",
                        principalColumn: "CopyId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Reservations_LoanItems",
                        column: x => x.LoanItemId,
                        principalSchema: "public",
                        principalTable: "LoanItems",
                        principalColumn: "LoanItemId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Reservations_Members",
                        column: x => x.MemberId,
                        principalSchema: "public",
                        principalTable: "Members",
                        principalColumn: "MemberId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Reservations_Resources",
                        column: x => x.ResourceId,
                        principalSchema: "public",
                        principalTable: "Resources",
                        principalColumn: "ResourceId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Reservations_StaffUsers",
                        column: x => x.CreatedBy,
                        principalSchema: "public",
                        principalTable: "StaffUsers",
                        principalColumn: "StaffId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "EmailNotifications",
                schema: "public",
                columns: table => new
                {
                    EmailId = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MemberId = table.Column<int>(type: "integer", nullable: false),
                    Type = table.Column<string>(type: "varchar(30)", maxLength: 30, nullable: false),
                    LoanItemId = table.Column<int>(type: "integer", nullable: true),
                    ReservationId = table.Column<int>(type: "integer", nullable: true),
                    ReminderDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Status = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false, defaultValue: "Pending"),
                    AttemptCount = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    LastError = table.Column<string>(type: "varchar(300)", maxLength: 300, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    SentAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmailNotifications", x => x.EmailId);
                    table.CheckConstraint("CK_EmailNotifications_AttemptCount", "\"AttemptCount\" BETWEEN 0 AND 3");
                    table.CheckConstraint("CK_EmailNotifications_ReminderDate", "(\"Type\" = 'OverdueReminder' AND \"ReminderDate\" IS NOT NULL) OR (\"Type\" IN ('HoldAvailable', 'HoldExpired') AND \"ReminderDate\" IS NULL)");
                    table.CheckConstraint("CK_EmailNotifications_SentAt", "(\"Status\" = 'Sent' AND \"SentAt\" IS NOT NULL) OR (\"Status\" <> 'Sent' AND \"SentAt\" IS NULL)");
                    table.CheckConstraint("CK_EmailNotifications_Status", "\"Status\" IN ('Pending', 'Sent', 'Failed')");
                    table.CheckConstraint("CK_EmailNotifications_Target", "(\"Type\" = 'OverdueReminder' AND \"LoanItemId\" IS NOT NULL AND \"ReservationId\" IS NULL) OR (\"Type\" IN ('HoldAvailable', 'HoldExpired') AND \"ReservationId\" IS NOT NULL AND \"LoanItemId\" IS NULL)");
                    table.CheckConstraint("CK_EmailNotifications_Type", "\"Type\" IN ('OverdueReminder', 'HoldAvailable', 'HoldExpired')");
                    table.ForeignKey(
                        name: "FK_EmailNotifications_LoanItems",
                        column: x => x.LoanItemId,
                        principalSchema: "public",
                        principalTable: "LoanItems",
                        principalColumn: "LoanItemId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EmailNotifications_Members",
                        column: x => x.MemberId,
                        principalSchema: "public",
                        principalTable: "Members",
                        principalColumn: "MemberId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EmailNotifications_Reservations",
                        column: x => x.ReservationId,
                        principalSchema: "public",
                        principalTable: "Reservations",
                        principalColumn: "ReservationId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Copies_ResourceId",
                schema: "public",
                table: "Copies",
                column: "ResourceId");

            migrationBuilder.CreateIndex(
                name: "UX_Copies_Barcode",
                schema: "public",
                table: "Copies",
                column: "Barcode",
                unique: true,
                filter: "\"Barcode\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_CopyResolutions_CopyId",
                schema: "public",
                table: "CopyResolutions",
                column: "CopyId");

            migrationBuilder.CreateIndex(
                name: "IX_CopyResolutions_ResolvedBy",
                schema: "public",
                table: "CopyResolutions",
                column: "ResolvedBy");

            migrationBuilder.CreateIndex(
                name: "UX_CopyResolutions_ReplacementCopyId",
                schema: "public",
                table: "CopyResolutions",
                column: "ReplacementCopyId",
                unique: true,
                filter: "\"ReplacementCopyId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_EmailNotifications_MemberId",
                schema: "public",
                table: "EmailNotifications",
                column: "MemberId");

            migrationBuilder.CreateIndex(
                name: "UX_EmailNotifications_HoldType",
                schema: "public",
                table: "EmailNotifications",
                columns: new[] { "ReservationId", "Type" },
                unique: true,
                filter: "\"Type\" IN ('HoldAvailable', 'HoldExpired')");

            migrationBuilder.CreateIndex(
                name: "UX_EmailNotifications_OverdueReminderDate",
                schema: "public",
                table: "EmailNotifications",
                columns: new[] { "LoanItemId", "ReminderDate" },
                unique: true,
                filter: "\"Type\" = 'OverdueReminder' AND \"ReminderDate\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_LibrarySettings_UpdatedBy",
                schema: "public",
                table: "LibrarySettings",
                column: "UpdatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_LoanItems_LoanId",
                schema: "public",
                table: "LoanItems",
                column: "LoanId");

            migrationBuilder.CreateIndex(
                name: "IX_LoanItems_ReturnedBy",
                schema: "public",
                table: "LoanItems",
                column: "ReturnedBy");

            migrationBuilder.CreateIndex(
                name: "UX_LoanItems_OpenCopyId",
                schema: "public",
                table: "LoanItems",
                column: "CopyId",
                unique: true,
                filter: "\"Status\" <> 'Closed'");

            migrationBuilder.CreateIndex(
                name: "IX_Loans_CheckedOutBy",
                schema: "public",
                table: "Loans",
                column: "CheckedOutBy");

            migrationBuilder.CreateIndex(
                name: "IX_Loans_MemberId",
                schema: "public",
                table: "Loans",
                column: "MemberId");

            migrationBuilder.CreateIndex(
                name: "UQ_MemberCategories_CategoryName",
                schema: "public",
                table: "MemberCategories",
                column: "CategoryName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Members_MemberCategoryId",
                schema: "public",
                table: "Members",
                column: "MemberCategoryId");

            migrationBuilder.CreateIndex(
                name: "UX_Members_IdType_IdNumber",
                schema: "public",
                table: "Members",
                columns: new[] { "IdType", "IdNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MemberStatusHistory_ChangedBy",
                schema: "public",
                table: "MemberStatusHistory",
                column: "ChangedBy");

            migrationBuilder.CreateIndex(
                name: "IX_MemberStatusHistory_MemberId",
                schema: "public",
                table: "MemberStatusHistory",
                column: "MemberId");

            migrationBuilder.CreateIndex(
                name: "IX_RenewalRequests_LoanItemId",
                schema: "public",
                table: "RenewalRequests",
                column: "LoanItemId");

            migrationBuilder.CreateIndex(
                name: "IX_RenewalRequests_ProcessedBy",
                schema: "public",
                table: "RenewalRequests",
                column: "ProcessedBy");

            migrationBuilder.CreateIndex(
                name: "IX_Reservations_CreatedBy",
                schema: "public",
                table: "Reservations",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_Reservations_MemberId",
                schema: "public",
                table: "Reservations",
                column: "MemberId");

            migrationBuilder.CreateIndex(
                name: "UX_Reservations_ActiveMemberResource",
                schema: "public",
                table: "Reservations",
                columns: new[] { "ResourceId", "MemberId" },
                unique: true,
                filter: "\"Status\" IN ('Waiting', 'Allocated')");

            migrationBuilder.CreateIndex(
                name: "UX_Reservations_AllocatedCopyId",
                schema: "public",
                table: "Reservations",
                column: "AllocatedCopyId",
                unique: true,
                filter: "\"Status\" = 'Allocated' AND \"AllocatedCopyId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_Reservations_LoanItemId",
                schema: "public",
                table: "Reservations",
                column: "LoanItemId",
                unique: true,
                filter: "\"LoanItemId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ResourceAuthors_AuthorId",
                schema: "public",
                table: "ResourceAuthors",
                column: "AuthorId");

            migrationBuilder.CreateIndex(
                name: "UQ_ResourceAuthors_Resource_Author",
                schema: "public",
                table: "ResourceAuthors",
                columns: new[] { "ResourceId", "AuthorId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_ResourceAuthors_Resource_AuthorOrder",
                schema: "public",
                table: "ResourceAuthors",
                columns: new[] { "ResourceId", "AuthorOrder" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Resources_ResourceTypeId",
                schema: "public",
                table: "Resources",
                column: "ResourceTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_Resources_SubjectCategoryId",
                schema: "public",
                table: "Resources",
                column: "SubjectCategoryId");

            migrationBuilder.CreateIndex(
                name: "UQ_ResourceTypes_TypeName",
                schema: "public",
                table: "ResourceTypes",
                column: "TypeName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_Roles_RoleName",
                schema: "public",
                table: "Roles",
                column: "RoleName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StaffUsers_RoleId",
                schema: "public",
                table: "StaffUsers",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "UQ_StaffUsers_Username",
                schema: "public",
                table: "StaffUsers",
                column: "Username",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_SubjectCategories_SubjectName",
                schema: "public",
                table: "SubjectCategories",
                column: "SubjectName",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CopyResolutions",
                schema: "public");

            migrationBuilder.DropTable(
                name: "EmailNotifications",
                schema: "public");

            migrationBuilder.DropTable(
                name: "LibrarySettings",
                schema: "public");

            migrationBuilder.DropTable(
                name: "MemberStatusHistory",
                schema: "public");

            migrationBuilder.DropTable(
                name: "RenewalRequests",
                schema: "public");

            migrationBuilder.DropTable(
                name: "ResourceAuthors",
                schema: "public");

            migrationBuilder.DropTable(
                name: "Reservations",
                schema: "public");

            migrationBuilder.DropTable(
                name: "Authors",
                schema: "public");

            migrationBuilder.DropTable(
                name: "LoanItems",
                schema: "public");

            migrationBuilder.DropTable(
                name: "Copies",
                schema: "public");

            migrationBuilder.DropTable(
                name: "Loans",
                schema: "public");

            migrationBuilder.DropTable(
                name: "Resources",
                schema: "public");

            migrationBuilder.DropTable(
                name: "Members",
                schema: "public");

            migrationBuilder.DropTable(
                name: "StaffUsers",
                schema: "public");

            migrationBuilder.DropTable(
                name: "ResourceTypes",
                schema: "public");

            migrationBuilder.DropTable(
                name: "SubjectCategories",
                schema: "public");

            migrationBuilder.DropTable(
                name: "MemberCategories",
                schema: "public");

            migrationBuilder.DropTable(
                name: "Roles",
                schema: "public");
        }
    }
}
