using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Viamatica.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "attentionstatus",
                columns: table => new
                {
                    statusid = table.Column<int>(type: "int", nullable: false),
                    description = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_attentionstatus", x => x.statusid);
                });

            migrationBuilder.CreateTable(
                name: "attentiontype",
                columns: table => new
                {
                    attentiontypeid = table.Column<string>(type: "varchar(3)", unicode: false, maxLength: 3, nullable: false),
                    description = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_attentiontype", x => x.attentiontypeid);
                });

            migrationBuilder.CreateTable(
                name: "client",
                columns: table => new
                {
                    clientid = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    lastname = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    identification = table.Column<string>(type: "varchar(13)", unicode: false, maxLength: 13, nullable: false),
                    email = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    phonenumber = table.Column<string>(type: "varchar(13)", unicode: false, maxLength: 13, nullable: false),
                    address = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    referenceaddress = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    status = table.Column<string>(type: "varchar(3)", unicode: false, maxLength: 3, nullable: false),
                    createdat = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    createdby = table.Column<int>(type: "int", nullable: true),
                    updatedat = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updatedby = table.Column<int>(type: "int", nullable: true),
                    isdeleted = table.Column<bool>(type: "bit", nullable: false),
                    deletedat = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    deletedby = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_client", x => x.clientid);
                });

            migrationBuilder.CreateTable(
                name: "menu",
                columns: table => new
                {
                    menuid = table.Column<int>(type: "int", nullable: false),
                    title = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    icon = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    route = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    displayorder = table.Column<int>(type: "int", nullable: false),
                    isactive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_menu", x => x.menuid);
                });

            migrationBuilder.CreateTable(
                name: "methodpayment",
                columns: table => new
                {
                    methodpaymentid = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    description = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    createdat = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    createdby = table.Column<int>(type: "int", nullable: true),
                    updatedat = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updatedby = table.Column<int>(type: "int", nullable: true),
                    isdeleted = table.Column<bool>(type: "bit", nullable: false),
                    deletedat = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    deletedby = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_methodpayment", x => x.methodpaymentid);
                });

            migrationBuilder.CreateTable(
                name: "rol",
                columns: table => new
                {
                    rolid = table.Column<int>(type: "int", nullable: false),
                    code = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    rolname = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_rol", x => x.rolid);
                });

            migrationBuilder.CreateTable(
                name: "service",
                columns: table => new
                {
                    serviceid = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    servicename = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    servicedescription = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    speedmbps = table.Column<int>(type: "int", nullable: false),
                    price = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    createdat = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    createdby = table.Column<int>(type: "int", nullable: true),
                    updatedat = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updatedby = table.Column<int>(type: "int", nullable: true),
                    isdeleted = table.Column<bool>(type: "bit", nullable: false),
                    deletedat = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    deletedby = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_service", x => x.serviceid);
                });

            migrationBuilder.CreateTable(
                name: "statuscontract",
                columns: table => new
                {
                    statusid = table.Column<string>(type: "varchar(3)", unicode: false, maxLength: 3, nullable: false),
                    description = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_statuscontract", x => x.statusid);
                });

            migrationBuilder.CreateTable(
                name: "userstatus",
                columns: table => new
                {
                    statusid = table.Column<string>(type: "varchar(3)", unicode: false, maxLength: 3, nullable: false),
                    description = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_userstatus", x => x.statusid);
                });

            migrationBuilder.CreateTable(
                name: "turnsequence",
                columns: table => new
                {
                    attentiontypeid = table.Column<string>(type: "varchar(3)", unicode: false, maxLength: 3, nullable: false),
                    turndate = table.Column<DateOnly>(type: "date", nullable: false),
                    lastnumber = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_turnsequence", x => new { x.attentiontypeid, x.turndate });
                    table.ForeignKey(
                        name: "FK_turnsequence_attentiontype_attentiontypeid",
                        column: x => x.attentiontypeid,
                        principalTable: "attentiontype",
                        principalColumn: "attentiontypeid",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "rolmenu",
                columns: table => new
                {
                    rol_rolid = table.Column<int>(type: "int", nullable: false),
                    menu_menuid = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_rolmenu", x => new { x.rol_rolid, x.menu_menuid });
                    table.ForeignKey(
                        name: "FK_rolmenu_menu_menu_menuid",
                        column: x => x.menu_menuid,
                        principalTable: "menu",
                        principalColumn: "menuid",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_rolmenu_rol_rol_rolid",
                        column: x => x.rol_rolid,
                        principalTable: "rol",
                        principalColumn: "rolid",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "device",
                columns: table => new
                {
                    deviceid = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    devicename = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    service_serviceid = table.Column<int>(type: "int", nullable: false),
                    createdat = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    createdby = table.Column<int>(type: "int", nullable: true),
                    updatedat = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updatedby = table.Column<int>(type: "int", nullable: true),
                    isdeleted = table.Column<bool>(type: "bit", nullable: false),
                    deletedat = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    deletedby = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_device", x => x.deviceid);
                    table.ForeignKey(
                        name: "FK_device_service_service_serviceid",
                        column: x => x.service_serviceid,
                        principalTable: "service",
                        principalColumn: "serviceid");
                });

            migrationBuilder.CreateTable(
                name: "contract",
                columns: table => new
                {
                    contractid = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    client_clientid = table.Column<int>(type: "int", nullable: false),
                    service_serviceid = table.Column<int>(type: "int", nullable: false),
                    methodpayment_methodpaymentid = table.Column<int>(type: "int", nullable: false),
                    statuscontract_statusid = table.Column<string>(type: "varchar(3)", unicode: false, maxLength: 3, nullable: false),
                    startdate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    enddate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    previouscontractid = table.Column<int>(type: "int", nullable: true),
                    createdat = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    createdby = table.Column<int>(type: "int", nullable: true),
                    updatedat = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updatedby = table.Column<int>(type: "int", nullable: true),
                    isdeleted = table.Column<bool>(type: "bit", nullable: false),
                    deletedat = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    deletedby = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_contract", x => x.contractid);
                    table.ForeignKey(
                        name: "FK_contract_client_client_clientid",
                        column: x => x.client_clientid,
                        principalTable: "client",
                        principalColumn: "clientid",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_contract_contract_previouscontractid",
                        column: x => x.previouscontractid,
                        principalTable: "contract",
                        principalColumn: "contractid");
                    table.ForeignKey(
                        name: "FK_contract_methodpayment_methodpayment_methodpaymentid",
                        column: x => x.methodpayment_methodpaymentid,
                        principalTable: "methodpayment",
                        principalColumn: "methodpaymentid",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_contract_service_service_serviceid",
                        column: x => x.service_serviceid,
                        principalTable: "service",
                        principalColumn: "serviceid",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_contract_statuscontract_statuscontract_statusid",
                        column: x => x.statuscontract_statusid,
                        principalTable: "statuscontract",
                        principalColumn: "statusid",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "user",
                columns: table => new
                {
                    userid = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    username = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    identification = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    firstname = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    lastname = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    password = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    rol_rolid = table.Column<int>(type: "int", nullable: false),
                    userstatus_statusid = table.Column<string>(type: "varchar(3)", unicode: false, maxLength: 3, nullable: false),
                    userapproval = table.Column<int>(type: "int", nullable: true),
                    dateapproval = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    failedloginattempts = table.Column<int>(type: "int", nullable: false),
                    lastloginat = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    emailhash = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: true),
                    identificationhash = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: true),
                    creationdate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    usercreate = table.Column<int>(type: "int", nullable: true),
                    updatedat = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updatedby = table.Column<int>(type: "int", nullable: true),
                    isdeleted = table.Column<bool>(type: "bit", nullable: false),
                    deletedat = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    deletedby = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user", x => x.userid);
                    table.ForeignKey(
                        name: "FK_user_rol_rol_rolid",
                        column: x => x.rol_rolid,
                        principalTable: "rol",
                        principalColumn: "rolid",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_user_userstatus_userstatus_statusid",
                        column: x => x.userstatus_statusid,
                        principalTable: "userstatus",
                        principalColumn: "statusid",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "cash",
                columns: table => new
                {
                    cashid = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    cashdescription = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    active = table.Column<bool>(type: "bit", nullable: false),
                    currentuserid = table.Column<int>(type: "int", nullable: true),
                    openedat = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    rowversion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    createdat = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    createdby = table.Column<int>(type: "int", nullable: true),
                    updatedat = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updatedby = table.Column<int>(type: "int", nullable: true),
                    isdeleted = table.Column<bool>(type: "bit", nullable: false),
                    deletedat = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    deletedby = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_cash", x => x.cashid);
                    table.ForeignKey(
                        name: "FK_cash_user_currentuserid",
                        column: x => x.currentuserid,
                        principalTable: "user",
                        principalColumn: "userid");
                });

            migrationBuilder.CreateTable(
                name: "passwordresettoken",
                columns: table => new
                {
                    tokenid = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    user_userid = table.Column<int>(type: "int", nullable: false),
                    tokenhash = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: false),
                    createdat = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    expiresat = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    usedat = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_passwordresettoken", x => x.tokenid);
                    table.ForeignKey(
                        name: "FK_passwordresettoken_user_user_userid",
                        column: x => x.user_userid,
                        principalTable: "user",
                        principalColumn: "userid",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "payments",
                columns: table => new
                {
                    paymentid = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    contract_contractid = table.Column<int>(type: "int", nullable: false),
                    client_clientid = table.Column<int>(type: "int", nullable: false),
                    methodpayment_methodpaymentid = table.Column<int>(type: "int", nullable: false),
                    amount = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    paymentdate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    reference = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    userid = table.Column<int>(type: "int", nullable: false),
                    createdat = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    createdby = table.Column<int>(type: "int", nullable: true),
                    updatedat = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updatedby = table.Column<int>(type: "int", nullable: true),
                    isdeleted = table.Column<bool>(type: "bit", nullable: false),
                    deletedat = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    deletedby = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_payments", x => x.paymentid);
                    table.ForeignKey(
                        name: "FK_payments_client_client_clientid",
                        column: x => x.client_clientid,
                        principalTable: "client",
                        principalColumn: "clientid",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_payments_contract_contract_contractid",
                        column: x => x.contract_contractid,
                        principalTable: "contract",
                        principalColumn: "contractid",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_payments_methodpayment_methodpayment_methodpaymentid",
                        column: x => x.methodpayment_methodpaymentid,
                        principalTable: "methodpayment",
                        principalColumn: "methodpaymentid",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_payments_user_userid",
                        column: x => x.userid,
                        principalTable: "user",
                        principalColumn: "userid",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "usersession",
                columns: table => new
                {
                    sessionid = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    user_userid = table.Column<int>(type: "int", nullable: false),
                    startedat = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    expiresat = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    endedat = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    endreason = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: true),
                    ipaddress = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    useragent = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_usersession", x => x.sessionid);
                    table.ForeignKey(
                        name: "FK_usersession_user_user_userid",
                        column: x => x.user_userid,
                        principalTable: "user",
                        principalColumn: "userid",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "turn",
                columns: table => new
                {
                    turnid = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    description = table.Column<string>(type: "varchar(7)", unicode: false, maxLength: 7, nullable: false),
                    date = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    turndate = table.Column<DateOnly>(type: "date", nullable: false),
                    cash_cashid = table.Column<int>(type: "int", nullable: false),
                    attentiontype_attentiontypeid = table.Column<string>(type: "varchar(3)", unicode: false, maxLength: 3, nullable: false),
                    usergestorid = table.Column<int>(type: "int", nullable: false),
                    status = table.Column<string>(type: "varchar(3)", unicode: false, maxLength: 3, nullable: false),
                    createdat = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    createdby = table.Column<int>(type: "int", nullable: true),
                    updatedat = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updatedby = table.Column<int>(type: "int", nullable: true),
                    isdeleted = table.Column<bool>(type: "bit", nullable: false),
                    deletedat = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    deletedby = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_turn", x => x.turnid);
                    table.ForeignKey(
                        name: "FK_turn_attentiontype_attentiontype_attentiontypeid",
                        column: x => x.attentiontype_attentiontypeid,
                        principalTable: "attentiontype",
                        principalColumn: "attentiontypeid",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_turn_cash_cash_cashid",
                        column: x => x.cash_cashid,
                        principalTable: "cash",
                        principalColumn: "cashid",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_turn_user_usergestorid",
                        column: x => x.usergestorid,
                        principalTable: "user",
                        principalColumn: "userid",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "usercash",
                columns: table => new
                {
                    usercashid = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    cash_cashid = table.Column<int>(type: "int", nullable: false),
                    user_userid = table.Column<int>(type: "int", nullable: false),
                    createdat = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    createdby = table.Column<int>(type: "int", nullable: true),
                    updatedat = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updatedby = table.Column<int>(type: "int", nullable: true),
                    isdeleted = table.Column<bool>(type: "bit", nullable: false),
                    deletedat = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    deletedby = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_usercash", x => x.usercashid);
                    table.ForeignKey(
                        name: "FK_usercash_cash_cash_cashid",
                        column: x => x.cash_cashid,
                        principalTable: "cash",
                        principalColumn: "cashid");
                    table.ForeignKey(
                        name: "FK_usercash_user_user_userid",
                        column: x => x.user_userid,
                        principalTable: "user",
                        principalColumn: "userid",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "attention",
                columns: table => new
                {
                    attentionid = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    turn_turnid = table.Column<int>(type: "int", nullable: false),
                    client_clientid = table.Column<int>(type: "int", nullable: false),
                    attentiontype_attentiontypeid = table.Column<string>(type: "varchar(3)", unicode: false, maxLength: 3, nullable: false),
                    attentionstatus_statusid = table.Column<int>(type: "int", nullable: false),
                    userid = table.Column<int>(type: "int", nullable: false),
                    startedat = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    finishedat = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    notes = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    createdat = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    createdby = table.Column<int>(type: "int", nullable: true),
                    updatedat = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updatedby = table.Column<int>(type: "int", nullable: true),
                    isdeleted = table.Column<bool>(type: "bit", nullable: false),
                    deletedat = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    deletedby = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_attention", x => x.attentionid);
                    table.ForeignKey(
                        name: "FK_attention_attentionstatus_attentionstatus_statusid",
                        column: x => x.attentionstatus_statusid,
                        principalTable: "attentionstatus",
                        principalColumn: "statusid",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_attention_attentiontype_attentiontype_attentiontypeid",
                        column: x => x.attentiontype_attentiontypeid,
                        principalTable: "attentiontype",
                        principalColumn: "attentiontypeid",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_attention_client_client_clientid",
                        column: x => x.client_clientid,
                        principalTable: "client",
                        principalColumn: "clientid",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_attention_turn_turn_turnid",
                        column: x => x.turn_turnid,
                        principalTable: "turn",
                        principalColumn: "turnid",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_attention_user_userid",
                        column: x => x.userid,
                        principalTable: "user",
                        principalColumn: "userid",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "attentionstatus",
                columns: new[] { "statusid", "description" },
                values: new object[,]
                {
                    { 1, "En atención" },
                    { 2, "Atendida" },
                    { 3, "Cancelada" }
                });

            migrationBuilder.InsertData(
                table: "attentiontype",
                columns: new[] { "attentiontypeid", "description" },
                values: new object[,]
                {
                    { "AC", "Atención al cliente" },
                    { "CS", "Contratación de servicio" },
                    { "PS", "Pago de servicio" }
                });

            migrationBuilder.InsertData(
                table: "menu",
                columns: new[] { "menuid", "displayorder", "icon", "isactive", "route", "title" },
                values: new object[,]
                {
                    { 1, 1, "home", true, "/welcome", "Inicio" },
                    { 2, 2, "monitoring", true, "/dashboard", "Dashboard" },
                    { 3, 3, "group", true, "/users", "Usuarios" },
                    { 4, 4, "point_of_sale", true, "/cashes", "Cajas" },
                    { 5, 5, "confirmation_number", true, "/turns", "Turnos" },
                    { 6, 6, "payments", true, "/cashier", "Procesos de caja" },
                    { 7, 7, "contacts", true, "/clients", "Clientes" }
                });

            migrationBuilder.InsertData(
                table: "rol",
                columns: new[] { "rolid", "code", "rolname" },
                values: new object[,]
                {
                    { 1, "ADMIN", "Administrador" },
                    { 2, "GESTOR", "Gestor" },
                    { 3, "CAJERO", "Cajero" }
                });

            migrationBuilder.InsertData(
                table: "statuscontract",
                columns: new[] { "statusid", "description" },
                values: new object[,]
                {
                    { "CAN", "Contrato cancelado" },
                    { "REN", "Renovación de servicio" },
                    { "SUS", "Contrato sustituido" },
                    { "VIG", "Contrato vigente" }
                });

            migrationBuilder.InsertData(
                table: "userstatus",
                columns: new[] { "statusid", "description" },
                values: new object[,]
                {
                    { "ACT", "Activo" },
                    { "BLO", "Bloqueado" },
                    { "INA", "Inactivo" },
                    { "PEN", "Pendiente de aprobación" }
                });

            migrationBuilder.InsertData(
                table: "rolmenu",
                columns: new[] { "menu_menuid", "rol_rolid" },
                values: new object[,]
                {
                    { 1, 1 },
                    { 2, 1 },
                    { 3, 1 },
                    { 4, 1 },
                    { 1, 2 },
                    { 3, 2 },
                    { 4, 2 },
                    { 5, 2 },
                    { 1, 3 },
                    { 6, 3 },
                    { 7, 3 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_attention_attentionstatus_statusid",
                table: "attention",
                column: "attentionstatus_statusid");

            migrationBuilder.CreateIndex(
                name: "IX_attention_attentiontype_attentiontypeid",
                table: "attention",
                column: "attentiontype_attentiontypeid");

            migrationBuilder.CreateIndex(
                name: "IX_attention_client_clientid",
                table: "attention",
                column: "client_clientid");

            migrationBuilder.CreateIndex(
                name: "IX_attention_turn_turnid",
                table: "attention",
                column: "turn_turnid");

            migrationBuilder.CreateIndex(
                name: "IX_attention_userid",
                table: "attention",
                column: "userid",
                unique: true,
                filter: "[attentionstatus_statusid] = 1 AND [isdeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_cash_currentuserid",
                table: "cash",
                column: "currentuserid",
                unique: true,
                filter: "[currentuserid] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_client_identification",
                table: "client",
                column: "identification",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_contract_client_clientid_statuscontract_statusid",
                table: "contract",
                columns: new[] { "client_clientid", "statuscontract_statusid" });

            migrationBuilder.CreateIndex(
                name: "IX_contract_methodpayment_methodpaymentid",
                table: "contract",
                column: "methodpayment_methodpaymentid");

            migrationBuilder.CreateIndex(
                name: "IX_contract_previouscontractid",
                table: "contract",
                column: "previouscontractid");

            migrationBuilder.CreateIndex(
                name: "IX_contract_service_serviceid",
                table: "contract",
                column: "service_serviceid");

            migrationBuilder.CreateIndex(
                name: "IX_contract_statuscontract_statusid",
                table: "contract",
                column: "statuscontract_statusid");

            migrationBuilder.CreateIndex(
                name: "IX_device_service_serviceid",
                table: "device",
                column: "service_serviceid");

            migrationBuilder.CreateIndex(
                name: "IX_passwordresettoken_tokenhash",
                table: "passwordresettoken",
                column: "tokenhash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_passwordresettoken_user_userid",
                table: "passwordresettoken",
                column: "user_userid");

            migrationBuilder.CreateIndex(
                name: "IX_payments_client_clientid",
                table: "payments",
                column: "client_clientid");

            migrationBuilder.CreateIndex(
                name: "IX_payments_contract_contractid",
                table: "payments",
                column: "contract_contractid");

            migrationBuilder.CreateIndex(
                name: "IX_payments_methodpayment_methodpaymentid",
                table: "payments",
                column: "methodpayment_methodpaymentid");

            migrationBuilder.CreateIndex(
                name: "IX_payments_userid",
                table: "payments",
                column: "userid");

            migrationBuilder.CreateIndex(
                name: "IX_rol_code",
                table: "rol",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_rolmenu_menu_menuid",
                table: "rolmenu",
                column: "menu_menuid");

            migrationBuilder.CreateIndex(
                name: "IX_service_servicename",
                table: "service",
                column: "servicename",
                unique: true,
                filter: "[isdeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_turn_attentiontype_attentiontypeid",
                table: "turn",
                column: "attentiontype_attentiontypeid");

            migrationBuilder.CreateIndex(
                name: "IX_turn_cash_cashid_status",
                table: "turn",
                columns: new[] { "cash_cashid", "status" });

            migrationBuilder.CreateIndex(
                name: "IX_turn_turndate_description",
                table: "turn",
                columns: new[] { "turndate", "description" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_turn_usergestorid",
                table: "turn",
                column: "usergestorid");

            migrationBuilder.CreateIndex(
                name: "IX_user_emailhash",
                table: "user",
                column: "emailhash",
                unique: true,
                filter: "[isdeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_user_identificationhash",
                table: "user",
                column: "identificationhash",
                unique: true,
                filter: "[isdeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_user_rol_rolid",
                table: "user",
                column: "rol_rolid");

            migrationBuilder.CreateIndex(
                name: "IX_user_username",
                table: "user",
                column: "username",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_user_userstatus_statusid",
                table: "user",
                column: "userstatus_statusid");

            migrationBuilder.CreateIndex(
                name: "IX_usercash_cash_cashid_user_userid",
                table: "usercash",
                columns: new[] { "cash_cashid", "user_userid" },
                unique: true,
                filter: "[isdeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_usercash_user_userid",
                table: "usercash",
                column: "user_userid");

            migrationBuilder.CreateIndex(
                name: "IX_usersession_user_userid_endedat",
                table: "usersession",
                columns: new[] { "user_userid", "endedat" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "attention");

            migrationBuilder.DropTable(
                name: "device");

            migrationBuilder.DropTable(
                name: "passwordresettoken");

            migrationBuilder.DropTable(
                name: "payments");

            migrationBuilder.DropTable(
                name: "rolmenu");

            migrationBuilder.DropTable(
                name: "turnsequence");

            migrationBuilder.DropTable(
                name: "usercash");

            migrationBuilder.DropTable(
                name: "usersession");

            migrationBuilder.DropTable(
                name: "attentionstatus");

            migrationBuilder.DropTable(
                name: "turn");

            migrationBuilder.DropTable(
                name: "contract");

            migrationBuilder.DropTable(
                name: "menu");

            migrationBuilder.DropTable(
                name: "attentiontype");

            migrationBuilder.DropTable(
                name: "cash");

            migrationBuilder.DropTable(
                name: "client");

            migrationBuilder.DropTable(
                name: "methodpayment");

            migrationBuilder.DropTable(
                name: "service");

            migrationBuilder.DropTable(
                name: "statuscontract");

            migrationBuilder.DropTable(
                name: "user");

            migrationBuilder.DropTable(
                name: "rol");

            migrationBuilder.DropTable(
                name: "userstatus");
        }
    }
}
