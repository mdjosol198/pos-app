# POS Application

A modern Point of Sale (POS) application built with .NET 8 and WPF, featuring a complete sales management system with product inventory, sales tracking, reporting, and cash drawer management.

## Features

### 🛒 Sales Management
- Quick barcode scanning for product lookup
- Real-time cart management with quantity adjustments
- Automatic tax calculation
- Receipt generation and sale completion
- Transaction history tracking

### 📦 Product Management
- Add, edit, and delete products
- Barcode support for quick product identification
- Stock tracking and inventory management
- Product search and filtering
- Unit of measure support

### 📊 Reports & Analytics
- Sales reports with date range filtering
- Product sales trends and charts
- Revenue analytics
- Export capabilities (Excel support via EPPlus)

### 💰 Cash Drawer Operations
- Cash drawer transaction tracking
- Opening and closing cash drawer
- Transaction history with user tracking
- Notes and transaction details

### 👥 User Management
- Role-based access control (Admin/Cashier)
- User authentication and authorization
- Secure password hashing
- Admin-only user management interface

## Screenshots

The application features a modern, clean interface with:
- Tabbed navigation for easy access to different modules
- Real-time data updates
- Responsive design optimized for point-of-sale workflows

## Requirements

### For Running the Application
- **Windows 10 or later** (64-bit) - for .NET 8.0 version
- **Windows 7 SP1 or later** (32-bit/64-bit) - for .NET 6.0 version
- No separate .NET installation required (self-contained deployment)

### For Building from Source
- **.NET 8 SDK** - for Windows 10+ builds
- **.NET 6 SDK** - for Windows 7/32-bit builds (download from [Microsoft](https://dotnet.microsoft.com/download/dotnet/6.0))
- **Inno Setup 6+** - for creating installers (download from [Inno Setup](https://jrsoftware.org/isdl.php))
- **Visual Studio 2022** or **VS Code** (recommended)

## Installation

### Option 1: Using the Installer (Recommended)

1. Download the installer from the `installer` folder:
   - `PosAppSetup-x64.exe` for Windows 10+ (64-bit)
   - `PosAppSetup-x86.exe` for Windows 7/32-bit systems

2. Run the installer and follow the setup wizard

3. The application will be installed to your AppData folder by default

4. Launch the application from the Start Menu or desktop shortcut

### Option 2: Portable Build

1. Download the portable build from the releases

2. Extract the files to your desired location

3. Run `PosApp.exe` directly

## Building from Source

### Quick Build

1. Clone the repository:
   ```bash
   git clone https://github.com/mdjosol198/pos-app.git
   cd pos-app
   ```

2. Restore dependencies:
   ```bash
   dotnet restore
   ```

3. Build the application:
   ```bash
   dotnet build PosApp/PosApp.csproj --configuration Release
   ```

4. Run the application:
   ```bash
   dotnet run --project PosApp/PosApp.csproj
   ```

### Creating an Installer

#### For Windows 10+ (64-bit)

1. Run the automated build script:
   ```batch
   build-installer.bat
   ```

   This script will:
   - Clean previous builds
   - Publish the application as self-contained
   - Automatically compile the Inno Setup installer (if Inno Setup is installed)

2. The installer will be created in the `installer` folder as `PosAppSetup-x64.exe`

#### For Windows 7 / 32-bit

1. Ensure .NET 6 SDK is installed

2. Run the Windows 7 build script:
   ```batch
   build-installer-x86.bat
   ```

3. Compile the installer using Inno Setup with `setup-x86.iss`

For detailed instructions, see [DEPLOYMENT.md](DEPLOYMENT.md)

## Usage

### First Time Setup

1. Launch the application

2. Login with default credentials:
   - **Username:** `admin`
   - **Password:** `admin` (change this immediately after first login)

3. Navigate to the Users tab (Admin only) to create additional users

### Making a Sale

1. Go to the **Sales** tab

2. Scan or search for products using the barcode scanner or search box

3. Double-click products or use the "Add to Cart" button

4. Adjust quantities as needed

5. Click "Complete Sale" to finalize the transaction

### Managing Products

1. Go to the **Products** tab

2. Click "Add Product" to create new products

3. Edit existing products by double-clicking them

4. Use the search box to quickly find products

### Viewing Reports

1. Go to the **Reports** tab

2. Select a date range

3. View sales summaries, charts, and analytics

4. Export reports to Excel if needed

### Cash Drawer Operations

1. Go to the **Cash Drawer** tab

2. Perform opening/closing operations

3. View transaction history

## Project Structure

```
pos-app/
├── PosApp/                    # Main application project
│   ├── Data/                  # Data access layer
│   │   ├── Database.cs       # SQLite database connection
│   │   ├── DatabaseInitializer.cs
│   │   ├── ProductRepository.cs
│   │   ├── SalesRepository.cs
│   │   └── UserRepository.cs
│   ├── Models/                # Data models
│   │   ├── Product.cs
│   │   ├── Sale.cs
│   │   ├── User.cs
│   │   └── ...
│   ├── Views/                 # WPF views and windows
│   │   ├── MainWindow.xaml
│   │   ├── SalesView.xaml
│   │   ├── ProductsView.xaml
│   │   └── ...
│   ├── Helpers/               # Utility classes
│   └── PosApp.csproj          # Project file
├── installer/                 # Built installer files
├── setup.iss                   # Inno Setup script
├── build-installer.bat        # Automated installer build script
└── README.md                  # This file
```

## Technologies Used

- **.NET 8.0** / **.NET 6.0** - Application framework
- **WPF (Windows Presentation Foundation)** - UI framework
- **SQLite** - Embedded database (via Microsoft.Data.Sqlite)
- **EPPlus** - Excel file generation
- **Inno Setup** - Installer creation

## Database

The application uses SQLite as its embedded database. The database file (`pos.db`) is automatically created in the application directory on first run. The database includes the following tables:

- **Users** - User accounts and authentication
- **Products** - Product catalog and inventory
- **Sales** - Sales transactions
- **SaleItems** - Individual items in each sale
- **CashDrawerTransactions** - Cash drawer operations

## Default Credentials

⚠️ **Security Warning:** Change the default password immediately after first login!

- **Username:** `admin`
- **Password:** `admin`
- **Role:** Admin

## Development

### Prerequisites

- .NET 8 SDK (or .NET 6 SDK for Windows 7 builds)
- Visual Studio 2022 or VS Code with C# extension
- Git

### Running in Debug Mode

```bash
dotnet run --project PosApp/PosApp.csproj
```

### Building for Release

```bash
dotnet publish PosApp/PosApp.csproj --configuration Release --runtime win-x64 --self-contained true
```

## Contributing

Contributions are welcome! Please feel free to submit a Pull Request.

1. Fork the repository
2. Create your feature branch (`git checkout -b feature/AmazingFeature`)
3. Commit your changes (`git commit -m 'Add some AmazingFeature'`)
4. Push to the branch (`git push origin feature/AmazingFeature`)
5. Open a Pull Request

## License

This project is open source and available under the [MIT License](LICENSE).

## Support

For issues, questions, or contributions, please open an issue on the [GitHub repository](https://github.com/mdjosol198/pos-app/issues).

## Acknowledgments

- Built with .NET and WPF
- SQLite for data persistence
- EPPlus for Excel export functionality

---

**Version:** 1.0.0  
**Last Updated:** 2025

