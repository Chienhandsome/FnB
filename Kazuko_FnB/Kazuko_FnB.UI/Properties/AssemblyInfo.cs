using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Infrastructure;
using Kazuko_FnB.Services;
using Kazuko_FnB.Data;

// General Information about an assembly is controlled through the following
// set of attributes. Change these attribute values to modify the information
// associated with an assembly.
[assembly: AssemblyTitle(AppBrand.Name)]
[assembly: AssemblyDescription("")]
[assembly: AssemblyConfiguration("")]
[assembly: AssemblyCompany("Kivaro")]
[assembly: AssemblyProduct(AppBrand.Name)]
[assembly: AssemblyCopyright("Copyright ©  2026")]
[assembly: AssemblyTrademark("")]
[assembly: AssemblyCulture("")]

// Setting ComVisible to false makes the types in this assembly not visible
// to COM components.  If you need to access a type in this assembly from
// COM, set the ComVisible attribute to true on that type.
[assembly: ComVisible(false)]

// The following GUID is for the ID of the typelib if this project is exposed to COM
[assembly: Guid("1aae1313-fe61-49ef-85d3-4e6c644eafa0")]

// Số phiên bản phát hành: chỉ sửa ở AppVersion.Number bên dưới. App đọc qua Application.ProductVersion,
// bộ cài đọc từ tệp exe đã build (installer/Build-Installer.ps1).
// AssemblyVersion giữ cố định, không hiện cho khách.
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion(Kazuko_FnB.UI.AppVersion.Number)]
[assembly: AssemblyInformationalVersion(Kazuko_FnB.UI.AppVersion.Number)]

namespace Kazuko_FnB.UI
{
    internal static class AppVersion
    {
        public const string Number = "1.1.2";
    }
}
