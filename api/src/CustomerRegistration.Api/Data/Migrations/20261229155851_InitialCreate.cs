using System;
using System.Net;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CustomerRegistration.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "customers",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    given_name = table.Column<string>(type: "text", nullable: false),
                    middle_name = table.Column<string>(type: "text", nullable: true),
                    family_name = table.Column<string>(type: "text", nullable: false),
                    suffix = table.Column<string>(type: "text", nullable: true),
                    date_of_birth = table.Column<DateOnly>(type: "date", nullable: false),
                    ssn_encrypted = table.Column<byte[]>(type: "bytea", nullable: false),
                    ssn_last4 = table.Column<string>(type: "char(4)", nullable: false),
                    ssn_hmac = table.Column<byte[]>(type: "bytea", nullable: false),
                    email = table.Column<string>(type: "text", nullable: false),
                    phone_e164 = table.Column<string>(type: "text", nullable: false),
                    street = table.Column<string>(type: "text", nullable: false),
                    unit = table.Column<string>(type: "text", nullable: true),
                    city = table.Column<string>(type: "text", nullable: false),
                    state = table.Column<string>(type: "text", nullable: false),
                    zip = table.Column<string>(type: "text", nullable: false),
                    address_start_date = table.Column<DateOnly>(type: "date", nullable: false),
                    housing_status = table.Column<string>(type: "text", nullable: false),
                    monthly_housing_payment = table.Column<decimal>(type: "numeric(12,2)", nullable: true),
                    employment_status = table.Column<string>(type: "text", nullable: false),
                    employer_name = table.Column<string>(type: "text", nullable: true),
                    job_title = table.Column<string>(type: "text", nullable: true),
                    employment_start_date = table.Column<DateOnly>(type: "date", nullable: true),
                    gross_annual_income = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                    id_type = table.Column<string>(type: "text", nullable: false),
                    id_issuing_authority = table.Column<string>(type: "text", nullable: false),
                    id_expiration_date = table.Column<DateOnly>(type: "date", nullable: false),
                    id_number_encrypted = table.Column<byte[]>(type: "bytea", nullable: false),
                    id_number_last4 = table.Column<string>(type: "char(4)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_customers", x => x.id);
                    table.CheckConstraint("ck_customers_ssn_hmac_length", "octet_length(ssn_hmac) = 32");
                });

            migrationBuilder.CreateTable(
                name: "consent_records",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    customer_id = table.Column<Guid>(type: "uuid", nullable: false),
                    consent_type = table.Column<string>(type: "text", nullable: false),
                    consent_version = table.Column<string>(type: "text", nullable: false),
                    accepted_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ip_address = table.Column<IPAddress>(type: "inet", nullable: false),
                    user_agent = table.Column<string>(type: "character varying(256)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_consent_records", x => x.id);
                    table.ForeignKey(
                        name: "fk_consent_records_customers_customer_id",
                        column: x => x.customer_id,
                        principalTable: "customers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_consent_records_customer_id",
                table: "consent_records",
                column: "customer_id");

            migrationBuilder.CreateIndex(
                name: "ux_customers_ssn_hmac",
                table: "customers",
                column: "ssn_hmac",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "consent_records");

            migrationBuilder.DropTable(
                name: "customers");
        }
    }
}
