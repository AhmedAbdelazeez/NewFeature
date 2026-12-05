using System.Collections.Generic;

namespace NewFeature.Services.ExcelImport
{
    // The approved single-sheet upload templates for the four back-office departments
    // (Compliance, Project Management, HR, Finance). Each one is deliberately small: one sheet,
    // under ten columns, every column something a department coordinator can fill in by hand
    // without pulling a report out of another system. The KPIs each department shows on the
    // executive dashboard are computed only from what these sheets actually carry.
    //
    // The generated .xlsx files that match these definitions live in Templates/ and are served
    // to users from wwwroot/templates/.
    public static class DepartmentTemplates
    {
        // ─────────── Compliance: one violations log ───────────
        public const string ComplianceDescription = "description";
        public const string ComplianceDepartment = "department";
        public const string ComplianceClassification = "classification";
        public const string ComplianceSeverity = "severity";
        public const string ComplianceStatus = "status";
        public const string ComplianceDetectionDate = "detectionDate";
        public const string ComplianceClosureDate = "closureDate";
        public const string ComplianceFine = "fine";

        public static ExcelTemplateDefinition Compliance { get; } = new()
        {
            TemplateName = "Compliance Violations Log (سجل مخالفات الامتثال)",
            IdentityColumnKey = ComplianceDescription,
            Columns = new List<ExcelColumnDefinition>
            {
                new() { Key = ComplianceDescription, DisplayName = "وصف المخالفة", Required = true,
                        HeaderAliases = new[] { "وصف المخالفة", "violation description" } },
                new() { Key = ComplianceDepartment, DisplayName = "الإدارة", Required = true,
                        HeaderAliases = new[] { "الإدارة", "الادارة", "department" } },
                new() { Key = ComplianceClassification, DisplayName = "التصنيف",
                        HeaderAliases = new[] { "التصنيف", "classification" } },
                new() { Key = ComplianceSeverity, DisplayName = "درجة الخطورة",
                        HeaderAliases = new[] { "الخطورة", "severity" } },
                new() { Key = ComplianceStatus, DisplayName = "الحالة", Required = true,
                        HeaderAliases = new[] { "الحالة", "status" } },
                new() { Key = ComplianceDetectionDate, DisplayName = "تاريخ الرصد", Required = true,
                        HeaderAliases = new[] { "تاريخ الرصد", "detection date" } },
                new() { Key = ComplianceClosureDate, DisplayName = "تاريخ الإغلاق",
                        HeaderAliases = new[] { "تاريخ الإغلاق", "تاريخ الاغلاق", "closure date" } },
                new() { Key = ComplianceFine, DisplayName = "قيمة الغرامة",
                        HeaderAliases = new[] { "الغرامة", "fine" } }
            }
        };

        // ─────────── Project Management: one projects register ───────────
        public const string ProjectName = "projectName";
        public const string ProjectClient = "client";
        public const string ProjectStartDate = "startDate";
        public const string ProjectEndDate = "endDate";
        public const string ProjectStatus = "status";
        public const string ProjectContractValue = "contractValue";
        public const string ProjectVehicles = "vehicles";
        public const string ProjectTrips = "trips";

        public static ExcelTemplateDefinition Projects { get; } = new()
        {
            TemplateName = "Projects Register (سجل المشاريع)",
            IdentityColumnKey = ProjectName,
            Columns = new List<ExcelColumnDefinition>
            {
                new() { Key = ProjectName, DisplayName = "اسم المشروع", Required = true,
                        HeaderAliases = new[] { "اسم المشروع", "project name" } },
                new() { Key = ProjectClient, DisplayName = "العميل", Required = true,
                        HeaderAliases = new[] { "العميل", "client" } },
                new() { Key = ProjectStartDate, DisplayName = "تاريخ البداية", Required = true,
                        HeaderAliases = new[] { "تاريخ البداية", "start date" } },
                new() { Key = ProjectEndDate, DisplayName = "تاريخ النهاية", Required = true,
                        HeaderAliases = new[] { "تاريخ النهاية", "end date" } },
                new() { Key = ProjectStatus, DisplayName = "الحالة", Required = true,
                        HeaderAliases = new[] { "الحالة", "status" } },
                new() { Key = ProjectContractValue, DisplayName = "قيمة العقد",
                        HeaderAliases = new[] { "قيمة العقد", "contract value" } },
                new() { Key = ProjectVehicles, DisplayName = "عدد الحافلات",
                        HeaderAliases = new[] { "عدد الحافلات", "vehicles" } },
                new() { Key = ProjectTrips, DisplayName = "عدد الرحلات",
                        HeaderAliases = new[] { "عدد الرحلات", "trips" } }
            }
        };

        // ─────────── Human Resources: one employee roster ───────────
        // The AX "current employees" export as Rawahel sends it (Employee, Arabic Name, Employee
        // Name, Department, Employee group, Work start date, Birth date, Nationality Id,
        // Qualification Id, Detailed status, Salary, Rating ...). A KPI-pack workbook whose first
        // sheet is a Dashboard is read from its Data sheet. The Arabic headers of the older
        // hand-filled template are still accepted.
        public const string HrEmployeeCode = "employeeCode";
        public const string HrEmployeeName = "employeeName";
        public const string HrEmployeeNameEn = "employeeNameEn";
        public const string HrDepartment = "department";
        public const string HrEmployeeGroup = "employeeGroup";
        public const string HrJobTitle = "jobTitle";
        public const string HrPhone = "phone";
        public const string HrJoinDate = "joinDate";
        public const string HrBirthDate = "birthDate";
        public const string HrNationality = "nationality";
        public const string HrQualification = "qualification";
        public const string HrEmploymentStatus = "employmentStatus";
        public const string HrSalary = "salary";
        public const string HrRating = "rating";

        public static ExcelTemplateDefinition Hr { get; } = new()
        {
            TemplateName = "Employee Roster (كشف الموظفين)",
            SheetNameAliases = new[] { "Data", "Employees", "الموظفين" },
            SheetDisplayName = "Data",
            AllowFirstSheetFallback = true,
            IdentityColumnKey = HrEmployeeName,
            Columns = new List<ExcelColumnDefinition>
            {
                new() { Key = HrEmployeeCode, DisplayName = "Employee (رقم الموظف)",
                        HeaderAliases = new[] { "Employee", "Personnel number", "رقم الموظف", "الرقم الوظيفي", "كود الموظف" } },
                new() { Key = HrEmployeeName, DisplayName = "Arabic Name (اسم الموظف)", Required = true,
                        HeaderAliases = new[] { "Arabic Name", "اسم الموظف", "الاسم العربي" } },
                new() { Key = HrEmployeeNameEn, DisplayName = "Employee Name (الاسم بالإنجليزي)",
                        HeaderAliases = new[] { "Employee Name", "English Name", "الاسم بالإنجليزي", "الاسم الإنجليزي" } },
                new() { Key = HrJobTitle, DisplayName = "Iqama Profession (المهنة)",
                        HeaderAliases = new[] { "Iqama Profession", "المسمى الوظيفي", "المسمى", "المهنة", "job title" } },
                new() { Key = HrDepartment, DisplayName = "Department (الإدارة)", Required = true,
                        HeaderAliases = new[] { "Department", "القسم", "الإدارة", "الادارة" } },
                new() { Key = HrEmployeeGroup, DisplayName = "Employee group (مجموعة الموظف)",
                        HeaderAliases = new[] { "Employee group", "مجموعة الموظف" } },
                new() { Key = HrJoinDate, DisplayName = "Work start date (تاريخ التعيين)", Required = true,
                        HeaderAliases = new[] { "Work start date", "تاريخ التعيين", "join date", "hire date" } },
                new() { Key = HrBirthDate, DisplayName = "Birth date (تاريخ الميلاد)",
                        HeaderAliases = new[] { "Birth date", "تاريخ الميلاد" } },
                new() { Key = HrNationality, DisplayName = "Nationality Id (الجنسية)",
                        HeaderAliases = new[] { "Nationality Id", "Nationality", "الجنسية" } },
                new() { Key = HrQualification, DisplayName = "Qualification Id (المؤهل)",
                        HeaderAliases = new[] { "Qualification Id", "Qualification", "المؤهل" } },
                new() { Key = HrEmploymentStatus, DisplayName = "Detailed status (حالة الموظف)",
                        HeaderAliases = new[] { "Detailed status", "حالة الموظف", "employment status" } },
                new() { Key = HrSalary, DisplayName = "Salary (الراتب)",
                        HeaderAliases = new[] { "Salary", "الراتب" } },
                new() { Key = HrRating, DisplayName = "Rating (التقييم)",
                        HeaderAliases = new[] { "Rating", "التقييم" } },
                new() { Key = HrPhone, DisplayName = "Phone (رقم الجوال)",
                        HeaderAliases = new[] { "Phone", "رقم الجوال", "الجوال" } }
            }
        };

        // ─────────── Fleet: the AX fixed-assets register (buses / service vehicles) ───────────
        // Rawahel sends two files with the same AX layout - one for buses, one for service
        // vehicles - each with a Dashboard sheet ahead of its "Data" sheet. The upload is told which
        // register it is; the columns below are the AX headers as exported.
        public const string FleetAssetNumber = "assetNumber";
        public const string FleetCompSerial = "compSerial";
        public const string FleetName = "name";
        public const string FleetPlate = "plate";
        public const string FleetChassis = "chassis";
        public const string FleetBusType = "busType";
        public const string FleetAirCond = "airCond";
        public const string FleetModelYear = "modelYear";
        public const string FleetOperatingCard = "operatingCard";
        public const string FleetResponsibility = "responsibility";
        public const string FleetDriverName = "driverName";
        public const string FleetResponsibility2 = "responsibility2";
        public const string FleetDriver2Name = "driver2Name";
        public const string FleetMaxKilo = "maxKilo";
        public const string FleetActualKm1 = "actualKm1";
        public const string FleetActualKm2 = "actualKm2";
        public const string FleetHighestKm = "highestKm";

        public static ExcelTemplateDefinition FleetRegister { get; } = new()
        {
            TemplateName = "سجل الأسطول من AX (Fleet Register)",
            SheetNameAliases = new[] { "Data", "Fleet", "Vehicles" },
            SheetDisplayName = "Data",
            AllowFirstSheetFallback = true,
            IdentityColumnKey = FleetAssetNumber,
            Columns = new List<ExcelColumnDefinition>
            {
                new() { Key = FleetCompSerial, DisplayName = "COMP. Serial (الرقم التسلسلي)",
                        HeaderAliases = new[] { "COMP. Serial", "COMP Serial", "الرقم التسلسلي" } },
                new() { Key = FleetAssetNumber, DisplayName = "Bus NO. (رقم الأصل)", Required = true,
                        HeaderAliases = new[] { "Bus NO.", "Bus NO", "Asset number", "رقم الأصل" } },
                new() { Key = FleetName, DisplayName = "Name (اسم المركبة)",
                        HeaderAliases = new[] { "Name", "Vehicle name", "اسم المركبة" } },
                new() { Key = FleetPlate, DisplayName = "ID NO. (رقم اللوحة)",
                        HeaderAliases = new[] { "ID NO.", "ID NO", "License Plate", "Vehicle Plate Number", "رقم اللوحة" } },
                new() { Key = FleetChassis, DisplayName = "Shasia NO. (رقم الشاصي)",
                        HeaderAliases = new[] { "Shasia NO.", "Chassis", "رقم الشاصي" } },
                new() { Key = FleetBusType, DisplayName = "Bus Type (نوع المركبة)",
                        HeaderAliases = new[] { "Bus Type", "Vehicle Type", "نوع المركبة", "نوع الحافلة" } },
                new() { Key = FleetAirCond, DisplayName = "Air COND. (تكييف)",
                        HeaderAliases = new[] { "Air COND.", "Air COND", "تكييف" } },
                new() { Key = FleetModelYear, DisplayName = "Model (سنة الصنع)",
                        HeaderAliases = new[] { "Model", "Model year", "سنة الصنع", "الموديل" } },
                new() { Key = FleetOperatingCard, DisplayName = "OPER. Card (بطاقة تشغيل)",
                        HeaderAliases = new[] { "OPER. Card", "OPER Card", "بطاقة تشغيل" } },
                new() { Key = FleetResponsibility, DisplayName = "Responsibility (المسؤول / Storage)",
                        HeaderAliases = new[] { "Responsibility", "المسؤول" } },
                new() { Key = FleetDriverName, DisplayName = "employeeNameBorrower (اسم السائق)",
                        HeaderAliases = new[] { "employeeNameBorrower", "اسم السائق" } },
                new() { Key = FleetResponsibility2, DisplayName = "Responsibility2 (السائق الثاني)",
                        HeaderAliases = new[] { "Responsibility2", "السائق الثاني" } },
                new() { Key = FleetDriver2Name, DisplayName = "employeeADDNameBorrower (اسم السائق الثاني)",
                        HeaderAliases = new[] { "employeeADDNameBorrower", "اسم السائق الثاني" } },
                new() { Key = FleetMaxKilo, DisplayName = "MAxkilo",
                        HeaderAliases = new[] { "MAxkilo", "Max KM" } },
                new() { Key = FleetActualKm1, DisplayName = "ActualKM1",
                        HeaderAliases = new[] { "ActualKM1" } },
                new() { Key = FleetActualKm2, DisplayName = "ActualKM2",
                        HeaderAliases = new[] { "ActualKM2" } },
                new() { Key = FleetHighestKm, DisplayName = "Highest KM (أعلى قراءة عداد)",
                        HeaderAliases = new[] { "Highest KM", "Mileage", "قراءة العداد" } }
            }
        };

        // ─────────── Warehouse: AX month-end inventory value ───────────
        // The "Data" sheet of Rawahel's Warehouse KPI package, read as-is: one line per item, per
        // warehouse, per month end. "Warehouse Group" is a lookup formula in their workbook; when
        // it is missing the importer looks the warehouse up in the package's "Warehouses" sheet.
        public const string WarehouseItemNumber = "itemNumber";
        public const string WarehouseItemGroup = "itemGroup";
        public const string WarehouseItemNameEn = "itemNameEn";
        public const string WarehouseItemNameAr = "itemNameAr";
        public const string WarehouseCode = "warehouse";
        public const string WarehouseQuantity = "quantity";
        public const string WarehouseUnitPrice = "unitPrice";
        public const string WarehouseCostAmount = "costAmount";
        public const string WarehouseAuditDate = "auditDate";
        public const string WarehouseGroupName = "warehouseGroup";

        public static ExcelTemplateDefinition WarehouseStock { get; } = new()
        {
            TemplateName = "قيمة المخزون من AX (Inventory value)",
            SheetNameAliases = new[] { "Data", "Stock", "Inventory" },
            SheetDisplayName = "Data",
            AllowFirstSheetFallback = true,
            IdentityColumnKey = WarehouseItemNumber,
            Columns = new List<ExcelColumnDefinition>
            {
                new() { Key = WarehouseItemNumber, DisplayName = "Item number (رقم الصنف)", Required = true,
                        HeaderAliases = new[] { "Item number", "Item No", "رقم الصنف" } },
                new() { Key = WarehouseItemGroup, DisplayName = "Item group (مجموعة الصنف)",
                        HeaderAliases = new[] { "Item group", "مجموعة الصنف" } },
                new() { Key = WarehouseItemNameEn, DisplayName = "Item name (English) (اسم الصنف)",
                        HeaderAliases = new[] { "Item name (English)", "اسم الصنف" } },
                new() { Key = WarehouseItemNameAr, DisplayName = "Item name (Arabic) (اسم الصنف بالعربي)",
                        HeaderAliases = new[] { "Item name (Arabic)", "اسم الصنف بالعربي" } },
                new() { Key = WarehouseCode, DisplayName = "Warehouse (المستودع)",
                        HeaderAliases = new[] { "Warehouse", "المستودع" } },
                new() { Key = WarehouseQuantity, DisplayName = "Quantity (الكمية)",
                        HeaderAliases = new[] { "Quantity", "الكمية" } },
                new() { Key = WarehouseUnitPrice, DisplayName = "Unit Price (سعر الوحدة)",
                        HeaderAliases = new[] { "Unit Price", "سعر الوحدة" } },
                new() { Key = WarehouseCostAmount, DisplayName = "Cost amount (القيمة)", Required = true,
                        HeaderAliases = new[] { "Cost amount", "Cost value", "القيمة" } },
                new() { Key = WarehouseAuditDate, DisplayName = "Audit Date (نهاية الشهر)", Required = true,
                        HeaderAliases = new[] { "Audit Date", "Month end", "نهاية الشهر" } },
                new() { Key = WarehouseGroupName, DisplayName = "Warehouse Group (مجموعة المستودع)",
                        HeaderAliases = new[] { "Warehouse Group", "مجموعة المستودع" } }
            }
        };

        // ─────────── Maintenance: AX project item journal (parts and materials) ───────────
        // The "Data" sheet of Rawahel's Maintenance KPI package, read as-is. Its last four columns
        // (Cost (SAR), Month, Movement, New work order) are formulas over the others, so the
        // importer recomputes them instead of reading them.
        public const string PartsObject = "objectCode";
        public const string PartsObjectName = "objectName";
        public const string PartsObjectType = "objectType";
        public const string PartsWorkOrder = "workOrder";
        public const string PartsDate = "date";
        public const string PartsActualKm = "actualKm";
        public const string PartsCategory = "category";
        public const string PartsFaultType = "faultType";
        public const string PartsItemNumber = "itemNumber";
        public const string PartsItemName = "itemName";
        public const string PartsItemName2 = "itemName2";
        public const string PartsQuantity = "quantity";
        public const string PartsProductionPool = "productionPool";
        public const string PartsJournalType = "journalType";
        public const string PartsItemGroup = "itemGroup";
        public const string PartsCostValue = "costValue";
        public const string PartsUserId = "userId";

        public static ExcelTemplateDefinition MaintenanceParts { get; } = new()
        {
            TemplateName = "قطع الغيار والمواد لأوامر العمل من AX",
            SheetNameAliases = new[] { "Data", "Parts", "Journal" },
            SheetDisplayName = "Data",
            AllowFirstSheetFallback = true,
            IdentityColumnKey = PartsWorkOrder,
            Columns = new List<ExcelColumnDefinition>
            {
                new() { Key = PartsObject, DisplayName = "Object (رقم الحافلة / الأصل)", Required = true,
                        HeaderAliases = new[] { "Object", "رقم الأصل" } },
                new() { Key = PartsObjectName, DisplayName = "objectName (اسم الأصل)",
                        HeaderAliases = new[] { "objectName", "Object name", "اسم الأصل" } },
                new() { Key = PartsObjectType, DisplayName = "ObjectType (نوع الأصل)",
                        HeaderAliases = new[] { "ObjectType", "Object type", "نوع الأصل" } },
                new() { Key = PartsWorkOrder, DisplayName = "Work order (أمر العمل)", Required = true,
                        HeaderAliases = new[] { "Work order", "أمر العمل" } },
                new() { Key = PartsDate, DisplayName = "Date (التاريخ)", Required = true,
                        HeaderAliases = new[] { "Date", "التاريخ" } },
                new() { Key = PartsActualKm, DisplayName = "ActualKM (العداد)",
                        HeaderAliases = new[] { "ActualKM", "Actual KM", "العداد" } },
                new() { Key = PartsCategory, DisplayName = "Category (فئة الصيانة)",
                        HeaderAliases = new[] { "Category", "فئة الصيانة" } },
                new() { Key = PartsFaultType, DisplayName = "Fault type (نوع العطل)",
                        HeaderAliases = new[] { "Fault type", "نوع العطل" } },
                new() { Key = PartsItemNumber, DisplayName = "Item number (رقم الصنف)",
                        HeaderAliases = new[] { "Item number", "رقم الصنف" } },
                new() { Key = PartsItemName, DisplayName = "Item name (اسم الصنف)",
                        HeaderAliases = new[] { "Item name", "اسم الصنف" } },
                new() { Key = PartsItemName2, DisplayName = "Item name2 (اسم الصنف 2)",
                        HeaderAliases = new[] { "Item name2", "اسم الصنف 2" } },
                new() { Key = PartsQuantity, DisplayName = "Quantity (الكمية)",
                        HeaderAliases = new[] { "Quantity", "الكمية" } },
                new() { Key = PartsProductionPool, DisplayName = "Production pool (نظام المركبة)",
                        HeaderAliases = new[] { "Production pool", "نظام المركبة" } },
                new() { Key = PartsJournalType, DisplayName = "Journal type (نوع اليومية)",
                        HeaderAliases = new[] { "Journal type", "نوع اليومية" } },
                new() { Key = PartsItemGroup, DisplayName = "Item group (مجموعة الصنف)",
                        HeaderAliases = new[] { "Item group", "مجموعة الصنف" } },
                new() { Key = PartsCostValue, DisplayName = "Cost Value (قيمة التكلفة في AX)", Required = true,
                        HeaderAliases = new[] { "Cost Value", "قيمة التكلفة" } },
                new() { Key = PartsUserId, DisplayName = "User ID (المستخدم)",
                        HeaderAliases = new[] { "User ID", "المستخدم" } }
            }
        };

        // ─────────── Sales: AX rent order lines ───────────
        // The "Data" sheet of Rawahel's Sales KPI package ("Sales: rent orders"), read as-is.
        public const string OrderDeliveryDate = "deliveryDate";
        public const string OrderRentOrderNo = "rentOrderNo";
        public const string OrderCustomer = "customerCode";
        public const string OrderCustomerName = "customerName";
        public const string OrderDirection = "direction";
        public const string OrderDirectionName = "directionName";
        public const string OrderAdult = "adult";
        public const string OrderQuantity = "quantity";
        public const string OrderCompletedBuses = "completedBuses";
        public const string OrderAmount = "amount";
        public const string OrderLineStatus = "lineStatus";
        public const string OrderSalesPool = "salesPool";

        public static ExcelTemplateDefinition SalesOrders { get; } = new()
        {
            TemplateName = "بنود أوامر الإيجار (المبيعات) من AX",
            SheetNameAliases = new[] { "Data", "Sales", "Rent orders" },
            SheetDisplayName = "Data",
            AllowFirstSheetFallback = true,
            IdentityColumnKey = OrderRentOrderNo,
            Columns = new List<ExcelColumnDefinition>
            {
                new() { Key = OrderDeliveryDate, DisplayName = "DELV. Date (تاريخ التنفيذ)", Required = true,
                        HeaderAliases = new[] { "DELV. Date", "Delivery date", "تاريخ التنفيذ" } },
                new() { Key = OrderRentOrderNo, DisplayName = "Rent Order NO. (رقم أمر الإيجار)", Required = true,
                        HeaderAliases = new[] { "Rent Order NO.", "Rent order", "رقم أمر الإيجار" } },
                new() { Key = OrderCustomer, DisplayName = "Customer (رقم العميل)", Required = true,
                        HeaderAliases = new[] { "Customer", "رقم العميل" } },
                new() { Key = OrderCustomerName, DisplayName = "Customer name (اسم العميل)",
                        HeaderAliases = new[] { "Customer name", "اسم العميل" } },
                new() { Key = OrderDirection, DisplayName = "Direction (رمز المسار)",
                        HeaderAliases = new[] { "Direction", "رمز المسار" } },
                new() { Key = OrderDirectionName, DisplayName = "Direction Name (اسم المسار)",
                        HeaderAliases = new[] { "Direction Name", "اسم المسار" } },
                new() { Key = OrderAdult, DisplayName = "Adult (البالغون)",
                        HeaderAliases = new[] { "Adult", "البالغون" } },
                new() { Key = OrderQuantity, DisplayName = "Quantity (الحافلات المطلوبة)",
                        HeaderAliases = new[] { "Quantity", "الحافلات المطلوبة" } },
                new() { Key = OrderCompletedBuses, DisplayName = "Completed bus QTY (الحافلات المنفذة)",
                        HeaderAliases = new[] { "Completed bus QTY", "Completed buses", "الحافلات المنفذة" } },
                new() { Key = OrderAmount, DisplayName = "Amount (excl. VAT) (المبلغ بدون ضريبة)", Required = true,
                        HeaderAliases = new[] { "Amount (excl. VAT)", "Amount", "المبلغ بدون ضريبة" } },
                new() { Key = OrderLineStatus, DisplayName = "Line status (حالة البند)",
                        HeaderAliases = new[] { "Line status", "حالة البند" } },
                new() { Key = OrderSalesPool, DisplayName = "Sales pool (نوع البيع)",
                        HeaderAliases = new[] { "Sales pool", "نوع البيع" } }
            }
        };

        // ─────────── Umrah: the Umrah portal's pilgrims and vouchers ───────────
        // The "Data" sheets of Rawahel's two Umrah KPI packages, read as-is (Arabic headers exactly
        // as the portal exports them).
        public const string PilAgentNumber = "agentNumber";
        public const string PilAgentName = "agentName";
        public const string PilSubAgentCode = "subAgentCode";
        public const string PilSubAgentName = "subAgentName";
        public const string PilAgentCountry = "agentCountry";
        public const string PilGroupNumber = "groupNumber";
        public const string PilGroupName = "groupName";
        public const string PilPilgrimNumber = "pilgrimNumber";
        public const string PilNationality = "nationality";
        public const string PilGender = "gender";
        public const string PilEntryDate = "entryDate";
        public const string PilArrivalFlight = "arrivalFlight";
        public const string PilEntryPort = "entryPort";
        public const string PilExitDate = "exitDate";
        public const string PilDepartureFlight = "departureFlight";
        public const string PilExitPort = "exitPort";
        public const string PilStayDays = "stayDays";
        public const string PilProgrammeDays = "programmeDays";
        public const string PilRemainingStayDays = "remainingStayDays";
        public const string PilVisaIssueDate = "visaIssueDate";
        public const string PilVisaType = "visaType";
        public const string PilStatus = "status";
        public const string PilExited = "exited";
        public const string PilB2C = "individualB2C";
        public const string PilInKingdom = "inKingdom";
        public const string PilPresencePeriod = "presencePeriod";
        public const string PilVisaExtended = "visaExtended";
        public const string PilUmrahPermit = "umrahPermitIssued";
        public const string PilRawdahPermit = "rawdahPermitAdded";

        private static ExcelColumnDefinition Col(string key, string display, bool required = false, params string[] aliases) =>
            new() { Key = key, DisplayName = display, Required = required, HeaderAliases = aliases.Length > 0 ? aliases : new[] { display } };

        public static ExcelTemplateDefinition UmrahPilgrims { get; } = new()
        {
            TemplateName = "المعتمرون من منصة العمرة",
            SheetNameAliases = new[] { "Data", "Pilgrims", "المعتمرون" },
            SheetDisplayName = "Data",
            AllowFirstSheetFallback = true,
            IdentityColumnKey = PilPilgrimNumber,
            Columns = new List<ExcelColumnDefinition>
            {
                Col(PilAgentNumber, "رقم الوكيل"),
                Col(PilAgentName, "اسم الوكيل"),
                Col(PilSubAgentCode, "كود الوكيل الفرعي"),
                Col(PilSubAgentName, "الوكيل الفرعي"),
                Col(PilAgentCountry, "دولة الوكيل"),
                Col(PilGroupNumber, "رقم المجموعة", true),
                Col(PilGroupName, "اسم المجموعة"),
                Col(PilPilgrimNumber, "رقم المعتمر في النظام", true, "رقم المعتمر في النظام", "رقم المعتمر"),
                Col(PilNationality, "الجنسية"),
                Col(PilGender, "النوع"),
                Col(PilEntryDate, "تاريخ الدخول"),
                Col(PilArrivalFlight, "رقم رحلة الوصول"),
                Col(PilEntryPort, "منفذ الدخول"),
                Col(PilExitDate, "تاريخ الخروج"),
                Col(PilDepartureFlight, "رقم رحلة المغادرة"),
                Col(PilExitPort, "منفذ الخروج"),
                Col(PilStayDays, "عدد ايام الاقامة", false, "عدد ايام الاقامة", "عدد أيام الإقامة"),
                Col(PilProgrammeDays, "مده البرنامج", false, "مده البرنامج", "مدة البرنامج"),
                Col(PilRemainingStayDays, "المدة المتبقية من الإقامة"),
                Col(PilVisaIssueDate, "تاريخ اصدار التأشيرة", false, "تاريخ اصدار التأشيرة", "تاريخ إصدار التأشيرة"),
                Col(PilVisaType, "نوع التأشيرة"),
                Col(PilStatus, "حالة المعتمر", true),
                Col(PilExited, "حالة الخروج"),
                Col(PilB2C, "عمرة الافراد - B2C"),
                Col(PilInKingdom, "متواجد داخل المملكة"),
                Col(PilPresencePeriod, "فترة التواجد"),
                Col(PilVisaExtended, "تمديد التأشيرة"),
                Col(PilUmrahPermit, "اصدار تصريح عمرة"),
                Col(PilRawdahPermit, "اضافة اصدار تصريح روضة")
            }
        };

        public const string VouNumber = "voucherNumber";
        public const string VouAgentName = "agentName";
        public const string VouAgentNumber = "agentNumber";
        public const string VouSubAgentName = "subAgentName";
        public const string VouSubAgentCode = "subAgentCode";
        public const string VouGroupNumber = "groupNumber";
        public const string VouGroupName = "groupName";
        public const string VouPilgrims = "pilgrims";
        public const string VouIssueDate = "issueDate";
        public const string VouExpiryDate = "expiryDate";
        public const string VouStatus = "status";
        public const string VouGroundServices = "groundServices";
        public const string VouEServices = "eServices";
        public const string VouVisaFees = "visaFees";
        public const string VouInsurance = "insurance";
        public const string VouEnrichment = "enrichment";
        public const string VouAdditional = "additional";
        public const string VouTransport = "transport";
        public const string VouHotels = "hotels";
        public const string VouMakkahHotels = "makkahHotels";
        public const string VouMadinahHotels = "madinahHotels";
        public const string VouProgrammeDays = "programmeDays";
        public const string VouReturned = "returnedToUmrahCompany";
        public const string VouTotal = "totalAmount";

        public static ExcelTemplateDefinition UmrahVouchers { get; } = new()
        {
            TemplateName = "فواتير منصة العمرة",
            SheetNameAliases = new[] { "Data", "Vouchers", "الفواتير" },
            SheetDisplayName = "Data",
            AllowFirstSheetFallback = true,
            IdentityColumnKey = VouNumber,
            Columns = new List<ExcelColumnDefinition>
            {
                Col(VouNumber, "رقم الفاتورة", true),
                Col(VouAgentName, "اسم الوكيل"),
                Col(VouAgentNumber, "رقم الوكيل"),
                Col(VouSubAgentName, "الوكيل الفرعي"),
                Col(VouSubAgentCode, "كود الوكيل الفرعي"),
                Col(VouGroupNumber, "رقم المجموعة"),
                Col(VouGroupName, "اسم المجموعة"),
                Col(VouPilgrims, "عدد المعتمرين", true),
                Col(VouIssueDate, "تاريخ الاصدار", true, "تاريخ الاصدار", "تاريخ الإصدار"),
                Col(VouExpiryDate, "تاريخ الانتهاء"),
                Col(VouStatus, "حالة الفاتورة"),
                Col(VouGroundServices, "اجمالي الخدمات الارضية"),
                Col(VouEServices, "اجمالي رسوم وأجور الخدمات الالكترونية"),
                Col(VouVisaFees, "رسوم التأشيرة"),
                Col(VouInsurance, "اجمالي خدمات التامين"),
                Col(VouEnrichment, "اجمالي الخدمات الاثرائية"),
                Col(VouAdditional, "اجمالي الخدمات الاضافية"),
                Col(VouTransport, "اجمالي النقل"),
                Col(VouHotels, "اجمالي الفنادق"),
                Col(VouMakkahHotels, "فنادق مكة المكرمة"),
                Col(VouMadinahHotels, "فنادق المدينة المنورة"),
                Col(VouProgrammeDays, "مدة البرنامج", false, "مدة البرنامج", "مده البرنامج"),
                Col(VouReturned, "اجمالي المبلغ المرتجع لشركة العمرة"),
                Col(VouTotal, "المبلغ الاجمالي", true, "المبلغ الاجمالي", "المبلغ الإجمالي")
            }
        };

        // ─────────── Finance: two templates, the account tree and the monthly figures ───────────
        // The chart of accounts (COA) is reference data that changes a few times a year; the trial
        // balance arrives every month. They are uploaded as two separate files for exactly that
        // reason, each with its own template and its own page, and the account tree is what every
        // uploaded figure is classified through. FinanceChartOfAccounts/FinanceBalances below stay
        // sheet-targeted for the older single-workbook upload that carried both sheets at once;
        // FinanceChartOfAccountsFile/FinanceBalancesFile are the standalone ones, which also accept
        // a file whose sheet was renamed.
        public const string FinanceAccountNumber = "accountNumber";
        public const string FinanceAccountName = "accountName";
        public const string FinanceMapping = "mapping";
        public const string FinanceBsClassification = "bsClassification";
        public const string FinanceIsClassification = "isClassification";
        public const string FinanceRsmClassification = "rsmClassification";
        public const string FinanceManagementClassification = "managementClassification";
        public const string FinanceRevenueMainClassification = "revenueMainClassification";
        public const string FinanceRevenueSubClassification = "revenueSubClassification";

        // The account tree's columns, exactly as their own COA sheet spells them.
        private static List<ExcelColumnDefinition> ChartOfAccountColumns() => new()
        {
            new() { Key = FinanceAccountNumber, DisplayName = "رقم الحساب (Account #)", Required = true,
                    HeaderAliases = new[] { "Account #", "Account No", "Ledger account", "رقم الحساب" } },
            new() { Key = FinanceAccountName, DisplayName = "اسم الحساب (Account Name)", Required = true,
                    HeaderAliases = new[] { "Account Name", "اسم الحساب" } },
            // The Arabic grouping the balance-sheet KPI cards are built from ("نقد في الصندوق ولدى
            // البنوك", "ذمم مدينة بالصافي", "مصاريف مستحقة ومطلوبات اخرى"...).
            new() { Key = FinanceMapping, DisplayName = "التصنيف (Mapping)",
                    HeaderAliases = new[] { "Mapping" } },
            new() { Key = FinanceBsClassification, DisplayName = "تصنيف المركز المالي (BS Classification)",
                    HeaderAliases = new[] { "BS Classification" } },
            new() { Key = FinanceIsClassification, DisplayName = "تصنيف قائمة الدخل (IS Classification)",
                    HeaderAliases = new[] { "IS Classification" } },
            // The column every KPI bucket is derived from: its numeric prefix (5xxx assets, 6xxx
            // liabilities/equity, 7000 revenue, 71xx cost of sales, 72xx operating costs) is what
            // turns a raw balance into a revenue, a cost or a balance-sheet figure. Not marked
            // mandatory because their own COA leaves it blank on a few accounts that BS/IS
            // Classification still classifies, and the importer accepts any one of the three.
            new() { Key = FinanceRsmClassification, DisplayName = "تصنيف RSM (RSM Classification) - أو BS/IS Classification بدلاً منه",
                    HeaderAliases = new[] { "RSM Classification" } },
            new() { Key = FinanceManagementClassification, DisplayName = "التصنيف الإداري (Management Classification)",
                    HeaderAliases = new[] { "Management Classification" } },
            new() { Key = FinanceRevenueMainClassification, DisplayName = "التصنيف الرئيسي للإيرادات",
                    HeaderAliases = new[] { "Revenues Main Classification" } },
            new() { Key = FinanceRevenueSubClassification, DisplayName = "التصنيف الفرعي للإيرادات",
                    HeaderAliases = new[] { "Revenues Sub Classification" } }
        };

        public static ExcelTemplateDefinition FinanceChartOfAccounts { get; } = new()
        {
            TemplateName = "نموذج شجرة الحسابات (COA)",
            SheetNameAliases = new[] { "COA", "شجرة الحسابات" },
            SheetDisplayName = "COA",
            IdentityColumnKey = FinanceAccountNumber,
            Columns = ChartOfAccountColumns()
        };

        // The standalone COA upload: the same contract, but a file whose single sheet was renamed
        // (the accountant's own export often is) is read rather than rejected.
        public static ExcelTemplateDefinition FinanceChartOfAccountsFile { get; } = new()
        {
            TemplateName = "نموذج شجرة الحسابات (COA)",
            SheetNameAliases = new[] { "COA", "شجرة الحسابات" },
            SheetDisplayName = "COA",
            AllowFirstSheetFallback = true,
            IdentityColumnKey = FinanceAccountNumber,
            Columns = ChartOfAccountColumns()
        };

        public const string FinanceBalanceDate = "balanceDate";
        public const string FinanceBalanceBranch = "balanceBranch";
        public const string FinanceBalanceAccountNumber = "balanceAccountNumber";
        public const string FinanceBalanceAccountName = "balanceAccountName";
        public const string FinanceBalanceOpening = "balanceOpening";
        public const string FinanceBalanceDebit = "balanceDebit";
        public const string FinanceBalanceCredit = "balanceCredit";
        public const string FinanceBalanceAmount = "balance";

        // The monthly figures, mirroring the trial balance their accounting system exports: an
        // opening balance, the period's debits and credits. الحركة (Debit - Credit) and الرصيد
        // (BBF + الحركة) are computed on our side rather than typed, so a hand-edited total can
        // never contradict the debits and credits it was supposed to summarize. The Balance column
        // is still read when a file carries only a closing figure, which is what the first version
        // of this template asked for.
        private static List<ExcelColumnDefinition> BalanceColumns() => new()
        {
            new() { Key = FinanceBalanceDate, DisplayName = "تاريخ نهاية الفترة (Date)", Required = true,
                    HeaderAliases = new[] { "Date", "التاريخ" } },
            new() { Key = FinanceBalanceBranch, DisplayName = "الفرع (Branch) - يُترك فارغاً للفرع الواحد",
                    HeaderAliases = new[] { "Branch", "الفرع" } },
            new() { Key = FinanceBalanceAccountNumber, DisplayName = "رقم الحساب (Account No)", Required = true,
                    HeaderAliases = new[] { "Account No", "Account #", "Ledger account", "رقم الحساب" } },
            new() { Key = FinanceBalanceAccountName, DisplayName = "اسم الحساب (Account Name) - يُملأ من الشجرة إن تُرك فارغاً",
                    HeaderAliases = new[] { "Account Name", "اسم الحساب" } },
            new() { Key = FinanceBalanceOpening, DisplayName = "الرصيد الافتتاحي (BBF)",
                    HeaderAliases = new[] { "BBF", "Opening Balance", "الرصيد الافتتاحي" } },
            new() { Key = FinanceBalanceDebit, DisplayName = "مدين (Debit)",
                    HeaderAliases = new[] { "Debit", "مدين" } },
            new() { Key = FinanceBalanceCredit, DisplayName = "دائن (Credit)",
                    HeaderAliases = new[] { "Credit", "دائن" } },
            new() { Key = FinanceBalanceAmount, DisplayName = "الرصيد (Balance) - يُحسب تلقائياً إن تُرك فارغاً",
                    HeaderAliases = new[] { "Balance", "الرصيد" } }
        };

        public static ExcelTemplateDefinition FinanceBalances { get; } = new()
        {
            TemplateName = "نموذج الأرصدة والحركات المالية",
            SheetNameAliases = new[] { "الحركات المالية", "Balances", "Trial Balance", "TB" },
            SheetDisplayName = "الحركات المالية",
            IdentityColumnKey = FinanceBalanceAccountNumber,
            Columns = BalanceColumns()
        };

        // The standalone monthly upload.
        public static ExcelTemplateDefinition FinanceBalancesFile { get; } = new()
        {
            TemplateName = "نموذج الأرصدة والحركات المالية",
            SheetNameAliases = new[] { "الحركات المالية", "Balances", "Trial Balance", "TB" },
            SheetDisplayName = "الحركات المالية",
            AllowFirstSheetFallback = true,
            IdentityColumnKey = FinanceBalanceAccountNumber,
            Columns = BalanceColumns()
        };

        // ─────────── Sales: three templates, one page each ───────────
        // The customer roster (one sheet per fiscal year, the sheet name IS the year), the fleet
        // capacity snapshot and the daily operations log. Each is uploaded on its own page from its
        // own file; the combined workbook (all three sheets in one file) is still accepted. Headers
        // are the English ones Sales already uses in its approved workbook; the first alias is what
        // the downloadable template writes, the others are the Arabic spellings of their older AX /
        // operations-room exports. SalesService resolves them by exact name first, then by keyword.
        public const string SalesCustomerCode = "customerCode";
        public const string SalesCustomerName = "customerName";
        public const string SalesCustomerGroup = "customerGroup";
        public const string SalesCurrency = "currency";

        public static ExcelTemplateDefinition SalesCustomers { get; } = new()
        {
            TemplateName = "نموذج قائمة العملاء (Customer Roster)",
            IdentityColumnKey = SalesCustomerCode,
            Columns = new List<ExcelColumnDefinition>
            {
                new() { Key = SalesCustomerCode, DisplayName = "رقم حساب العميل (Order Account)", Required = true,
                        HeaderAliases = new[] { "Order Account", "حساب العميل", "رقم الحساب" } },
                new() { Key = SalesCustomerName, DisplayName = "اسم العميل (Name)", Required = true,
                        HeaderAliases = new[] { "Name", "اسم العميل", "أسم العميل", "Customer Name" } },
                new() { Key = SalesCustomerGroup, DisplayName = "فئة العميل (Customer Group) مثل LCLCONT / FRNHAJ",
                        HeaderAliases = new[] { "Customer Group", "فئة العميل", "مجموعة العملاء" } },
                new() { Key = SalesCurrency, DisplayName = "العملة (Currency)",
                        HeaderAliases = new[] { "Currency", "العملة" } }
            }
        };

        public const string SalesBusCode = "busCode";
        public const string SalesBusType = "busType";
        public const string SalesCategory = "category";
        public const string SalesModelYear = "modelYear";
        public const string SalesNumberOfBuses = "numberOfBuses";
        public const string SalesSeatsPerBus = "seatsPerBus";
        public const string SalesTotalSeats = "totalSeats";

        public static ExcelTemplateDefinition SalesFleetCapacity { get; } = new()
        {
            TemplateName = "نموذج الطاقة الاستيعابية للأسطول (Fleet Capacity)",
            SheetDisplayName = "Fleet Capacity",
            IdentityColumnKey = SalesBusType,
            Columns = new List<ExcelColumnDefinition>
            {
                new() { Key = SalesBusCode, DisplayName = "كود الحافلة (Bus Code)",
                        HeaderAliases = new[] { "Bus Code", "كود الحافلة", "الحافلة" } },
                new() { Key = SalesBusType, DisplayName = "نوع الحافلة / الشركة المصنعة (Bus Type)", Required = true,
                        HeaderAliases = new[] { "Bus Type", "نوع الحافلة" } },
                new() { Key = SalesCategory, DisplayName = "الفئة (Category) مثل Coach / VIP",
                        HeaderAliases = new[] { "Category", "الفئة" } },
                new() { Key = SalesModelYear, DisplayName = "سنة الموديل (Model Year)",
                        HeaderAliases = new[] { "Model Year", "الموديل" } },
                new() { Key = SalesNumberOfBuses, DisplayName = "عدد الحافلات (Number of Buses)", Required = true,
                        HeaderAliases = new[] { "Number of Buses", "عدد الحافلات" } },
                new() { Key = SalesSeatsPerBus, DisplayName = "عدد المقاعد للحافلة (Seats per Bus)", Required = true,
                        HeaderAliases = new[] { "Seats per Bus", "عدد المقاعد" } },
                new() { Key = SalesTotalSeats, DisplayName = "إجمالي المقاعد (Total Seats) - يُحسب تلقائياً إن تُرك فارغاً",
                        HeaderAliases = new[] { "Total Seats", "اجمالي المقاعد", "إجمالي المقاعد" } }
            }
        };

        public const string SalesRentalOrderNumber = "rentalOrderNumber";
        public const string SalesConfirmationNumber = "confirmationNumber";
        public const string SalesRequestType = "requestType";
        public const string SalesOpsCustomerName = "customerName";
        public const string SalesExecutionPoint = "executionPoint";
        public const string SalesDirection = "direction";
        public const string SalesBusTypeCode = "busTypeCode";
        public const string SalesOperationalCount = "operationalCount";
        public const string SalesScheduledBuses = "scheduledBuses";
        public const string SalesExecutionDate = "executionDate";
        public const string SalesExecutionTime = "executionTime";
        public const string SalesNotes = "notes";

        public static ExcelTemplateDefinition SalesDailyOperations { get; } = new()
        {
            TemplateName = "نموذج التشغيل اليومي (Daily Operations)",
            SheetDisplayName = "Daily Operations",
            IdentityColumnKey = SalesOpsCustomerName,
            Columns = new List<ExcelColumnDefinition>
            {
                new() { Key = SalesRentalOrderNumber, DisplayName = "رقم أمر الإيجار (Rental Order Number)",
                        HeaderAliases = new[] { "Rental Order Number", "رقم أمر الايجار", "رقم امر الايجار", "Rental Order" } },
                new() { Key = SalesConfirmationNumber, DisplayName = "رقم التعميد (Confirmation Number)",
                        HeaderAliases = new[] { "Confirmation Number", "رقم التعميد" } },
                new() { Key = SalesRequestType, DisplayName = "نوع الطلب (Request Type) خارجي / داخلي",
                        HeaderAliases = new[] { "Request Type", "طلب العميل" } },
                new() { Key = SalesOpsCustomerName, DisplayName = "اسم العميل (Customer Name)", Required = true,
                        HeaderAliases = new[] { "Customer Name", "أسم العميل", "اسم العميل" } },
                new() { Key = SalesExecutionPoint, DisplayName = "المنفذ (Execution Point)",
                        HeaderAliases = new[] { "Execution Point", "المنفذ" } },
                new() { Key = SalesDirection, DisplayName = "الاتجاه (Direction)",
                        HeaderAliases = new[] { "Direction", "الاتجاه", "كود الاتجاة" } },
                new() { Key = SalesBusTypeCode, DisplayName = "نوع الحافلة (Bus Type Code)",
                        HeaderAliases = new[] { "Bus Type Code", "نوع الحافلة" } },
                new() { Key = SalesOperationalCount, DisplayName = "عدد الحافلات المطلوبة (Operational Count)", Required = true,
                        HeaderAliases = new[] { "Operational Count", "العدد التشغيلى", "العدد التشغيلي" } },
                new() { Key = SalesScheduledBuses, DisplayName = "الحافلات المجدولة (Scheduled Buses) - يُترك فارغاً إن لم تُجدول",
                        Required = true,
                        HeaderAliases = new[] { "Scheduled Buses", "الحافلات المجدولة" } },
                new() { Key = SalesExecutionDate, DisplayName = "تاريخ التنفيذ (Execution Date)", Required = true,
                        HeaderAliases = new[] { "Execution Date", "تاريخ التنفيذ" } },
                new() { Key = SalesExecutionTime, DisplayName = "وقت التنفيذ (Execution Time) مثل 06:00",
                        HeaderAliases = new[] { "Execution Time", "وقت التنفيذ" } },
                new() { Key = SalesNotes, DisplayName = "ملاحظات (Notes)",
                        HeaderAliases = new[] { "Notes", "ملاحظات" } }
            }
        };

        // ─────────── Maintenance: one internal work-orders log ───────────
        // Mirrors the workshop's own "Internal work orders" sheet exactly. Technicians 2-4 are the
        // extra hands assigned to the same job and are left optional, because most work orders are
        // closed by one technician and forcing three more names would only push coordinators into
        // typing filler.
        public const string MaintenanceWorkOrderNumber = "workOrderNumber";
        public const string MaintenanceBusNumber = "busNumber";
        public const string MaintenanceOdometer = "odometer";
        public const string MaintenanceBreakdownDescription = "breakdownDescription";
        public const string MaintenanceDateIn = "dateIn";
        public const string MaintenanceTimeIn = "timeIn";
        public const string MaintenanceDateOut = "dateOut";
        public const string MaintenanceTimeOut = "timeOut";
        public const string MaintenanceTechnician1 = "technician1";
        public const string MaintenanceTechnician2 = "technician2";
        public const string MaintenanceTechnician3 = "technician3";
        public const string MaintenanceTechnician4 = "technician4";
        public const string MaintenanceStatus = "status";
        public const string MaintenanceSupervisor = "supervisor";
        public const string MaintenanceNotes = "notes";

        public static ExcelTemplateDefinition Maintenance { get; } = new()
        {
            TemplateName = "سجل أوامر العمل الداخلية (Internal Work Orders)",
            SheetNameAliases = new[] { "Internal work orders", "أوامر العمل" },
            SheetDisplayName = "Internal work orders",
            IdentityColumnKey = MaintenanceWorkOrderNumber,
            Columns = new List<ExcelColumnDefinition>
            {
                new() { Key = MaintenanceWorkOrderNumber, DisplayName = "رقم امر العمل", Required = true,
                        HeaderAliases = new[] { "رقم امر العمل", "رقم أمر العمل", "work order" } },
                new() { Key = MaintenanceBusNumber, DisplayName = "رقم الحافلة", Required = true,
                        HeaderAliases = new[] { "رقم الحافلة", "رقم الحافغلة", "bus number", "bus no" } },
                new() { Key = MaintenanceOdometer, DisplayName = "عداد كم الحالي",
                        HeaderAliases = new[] { "عداد", "odometer", "km" } },
                new() { Key = MaintenanceBreakdownDescription, DisplayName = "وصف العطل", Required = true,
                        HeaderAliases = new[] { "وصف العطل", "breakdown", "fault" } },
                new() { Key = MaintenanceDateIn, DisplayName = "التاريخ الدخول", Required = true,
                        HeaderAliases = new[] { "التاريخ الدخول", "تاريخ الدخول", "date in" } },
                new() { Key = MaintenanceTimeIn, DisplayName = "ساعة الدخول",
                        HeaderAliases = new[] { "ساعة الدخول", "time in" } },
                new() { Key = MaintenanceDateOut, DisplayName = "تاريخ الخروج",
                        HeaderAliases = new[] { "تاريخ الخروج", "التاريخ الخروج", "date out" } },
                new() { Key = MaintenanceTimeOut, DisplayName = "ساعة الخروج",
                        HeaderAliases = new[] { "ساعة الخروج", "time out" } },
                new() { Key = MaintenanceTechnician1, DisplayName = "اسم الفنى 1", Required = true,
                        HeaderAliases = new[] { "اسم الفنى 1", "اسم الفني 1", "technician 1" } },
                new() { Key = MaintenanceTechnician2, DisplayName = "اسم الفنى 2",
                        HeaderAliases = new[] { "اسم الفنى 2", "اسم الفني 2", "technician 2" } },
                new() { Key = MaintenanceTechnician3, DisplayName = "اسم الفنى 3",
                        HeaderAliases = new[] { "اسم الفنى 3", "اسم الفني 3", "technician 3" } },
                new() { Key = MaintenanceTechnician4, DisplayName = "اسم الفنى 4",
                        HeaderAliases = new[] { "اسم الفنى 4", "اسم الفني 4", "technician 4" } },
                new() { Key = MaintenanceStatus, DisplayName = "حالة", Required = true,
                        HeaderAliases = new[] { "حالة", "الحالة", "status" } },
                new() { Key = MaintenanceSupervisor, DisplayName = "اسم المشرف",
                        HeaderAliases = new[] { "اسم المشرف", "المشرف", "supervisor" } },
                new() { Key = MaintenanceNotes, DisplayName = "ملاحظات",
                        HeaderAliases = new[] { "ملاحظات", "ملاحظة", "notes", "remarks" } }
            }
        };

        // ─────────── Operations: one dispatch/rental-order log ───────────
        // One row per bus assigned to a rental order on a given day - the sheet the operations
        // room already produces. Every Operations KPI on the executive dashboard is a count, a
        // distinct-count or a sum over exactly these columns.
        public const string OperationsDirection = "direction";
        public const string OperationsDirectionName = "directionName";
        public const string OperationsRentOrder = "rentOrder";
        public const string OperationsCustomerAccount = "customerAccount";
        public const string OperationsCustomerName = "customerName";
        public const string OperationsBusType = "busType";
        public const string OperationsBusNumber = "busNumber";
        public const string OperationsDeliveryDate = "deliveryDate";
        public const string OperationsExecuteTime = "executeTime";
        public const string OperationsPlannedStart = "plannedStart";
        public const string OperationsPlannedEnd = "plannedEnd";
        public const string OperationsDriverNo = "driverNo";
        public const string OperationsDriverName = "driverName";
        public const string OperationsAddDriverNo = "addDriverNo";
        public const string OperationsAddDriverName = "addDriverName";
        public const string OperationsLocation = "location";
        public const string OperationsFromLocation = "fromLocation";
        public const string OperationsToLocation = "toLocation";
        public const string OperationsActualKm = "actualKm";
        public const string OperationsDiesel = "diesel";
        public const string OperationsPlannedKm = "plannedKm";
        public const string OperationsAmount = "amount";
        public const string OperationsCompletion = "completion";

        // The columns of AX's "Operation Report", in AX's own order and spelling. Rawahel's KPI
        // package sends it as the "Data" sheet behind a "Dashboard" sheet, so the importer looks
        // for that sheet by name first and only falls back to the first sheet for a plain export.
        public static ExcelTemplateDefinition Operations { get; } = new()
        {
            TemplateName = "سجل أوامر التشغيل (Operations Dispatch Log)",
            SheetNameAliases = new[] { "Data", "Operations", "Operation Report" },
            SheetDisplayName = "Data",
            AllowFirstSheetFallback = true,
            IdentityColumnKey = OperationsRentOrder,
            Columns = new List<ExcelColumnDefinition>
            {
                // Several headers in this sheet are prefixes of others ("Direction" / "Direction
                // Name", "Location" / "From Location", "Driver Name" / "ADD. Driver Name"). The
                // engine resolves those by exact header name first, which is why each alias list
                // below spells the header out in full rather than relying on a keyword.
                new() { Key = OperationsDirection, DisplayName = "Direction (كود الخط)",
                        HeaderAliases = new[] { "Direction", "كود الخط" } },
                new() { Key = OperationsDirectionName, DisplayName = "Direction Name (اسم الخط)",
                        HeaderAliases = new[] { "Direction Name", "اسم الخط" } },
                new() { Key = OperationsRentOrder, DisplayName = "Rent Order (أمر الإيجار)", Required = true,
                        HeaderAliases = new[] { "Rent Order", "أمر الايجار", "امر الايجار" } },
                new() { Key = OperationsCustomerAccount, DisplayName = "Customer account (حساب العميل)",
                        HeaderAliases = new[] { "Customer account", "حساب العميل" } },
                new() { Key = OperationsCustomerName, DisplayName = "Name (اسم العميل)",
                        HeaderAliases = new[] { "Name", "اسم العميل" } },
                new() { Key = OperationsBusType, DisplayName = "Bus Type (نوع الحافلة)",
                        HeaderAliases = new[] { "Bus Type", "نوع الحافلة" } },
                new() { Key = OperationsBusNumber, DisplayName = "Bus number (رقم الحافلة)", Required = true,
                        HeaderAliases = new[] { "Bus number", "Bus No", "رقم الحافلة" } },
                new() { Key = OperationsDeliveryDate, DisplayName = "DELV. Date (تاريخ التنفيذ)", Required = true,
                        HeaderAliases = new[] { "DELV. Date", "DELV Date", "تاريخ التنفيذ" } },
                new() { Key = OperationsExecuteTime, DisplayName = "Execute Time (وقت التنفيذ)",
                        HeaderAliases = new[] { "Execute Time", "وقت التنفيذ" } },
                new() { Key = OperationsPlannedStart, DisplayName = "PlannedStart (بداية مخططة)",
                        HeaderAliases = new[] { "PlannedStart", "Planned Start" } },
                new() { Key = OperationsPlannedEnd, DisplayName = "PlannedEnd (نهاية مخططة)",
                        HeaderAliases = new[] { "PlannedEnd", "Planned End" } },
                new() { Key = OperationsDriverNo, DisplayName = "Driver NO. (رقم السائق)",
                        HeaderAliases = new[] { "Driver NO.", "Driver NO", "رقم السائق" } },
                new() { Key = OperationsDriverName, DisplayName = "Driver Name (اسم السائق)",
                        HeaderAliases = new[] { "Driver Name", "اسم السائق" } },
                new() { Key = OperationsAddDriverNo, DisplayName = "ADD. Driver (رقم السائق المساعد)",
                        HeaderAliases = new[] { "ADD. Driver", "رقم السائق المساعد" } },
                new() { Key = OperationsAddDriverName, DisplayName = "ADD. Driver Name (اسم السائق المساعد)",
                        HeaderAliases = new[] { "ADD. Driver Name", "اسم السائق المساعد" } },
                new() { Key = OperationsLocation, DisplayName = "Location (الموقع)",
                        HeaderAliases = new[] { "Location" } },
                new() { Key = OperationsFromLocation, DisplayName = "From Location (من)",
                        HeaderAliases = new[] { "From Location" } },
                new() { Key = OperationsToLocation, DisplayName = "To Location (إلى)",
                        HeaderAliases = new[] { "To Location" } },
                new() { Key = OperationsActualKm, DisplayName = "ActualKM (كم فعلي)",
                        HeaderAliases = new[] { "ActualKM", "Actual KM" } },
                new() { Key = OperationsDiesel, DisplayName = "Desiel (الديزل)",
                        HeaderAliases = new[] { "Desiel", "Diesel" } },
                new() { Key = OperationsPlannedKm, DisplayName = "PlannedKM (كم مخطط)",
                        HeaderAliases = new[] { "PlannedKM", "Planned KM" } },
                new() { Key = OperationsAmount, DisplayName = "Amount (مبلغ الرحلة)",
                        HeaderAliases = new[] { "Amount", "مبلغ الرحلة", "المبلغ" } },
                new() { Key = OperationsCompletion, DisplayName = "Completeion (حالة التنفيذ)", Required = true,
                        HeaderAliases = new[] { "Completeion", "Completion", "حالة التنفيذ" } }
            }
        };
    }
}
