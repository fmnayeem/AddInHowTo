# MyZenonAddIn - Advanced ZENON Copy & Replace Wizard

A comprehensive ZENON COPADATA add-in that provides advanced copy and replace functionality while preserving XML schema integrity. This add-in demonstrates both wizard and service extension capabilities for industrial automation systems.

## 🚀 Features

### Copy & Replace Wizard
- **Schema-Safe XML Processing**: Preserves ZENON COPADATA XML schema during copy operations
- **Advanced Replacement Rules**: Support for regex patterns and custom replacement logic
- **Object Type Support**: Variables, Screens, Functions, Alarms, and more
- **GUID Management**: Automatic generation of new GUIDs and reference updates
- **Preview Functionality**: Preview changes before execution
- **Batch Operations**: Process multiple objects simultaneously

### Background Service
- **Variable Monitoring**: Real-time monitoring of critical variables
- **Alarm Management**: Advanced alarm handling and statistics
- **Data Logging**: Automated logging of variable values with customizable intervals
- **System Health Monitoring**: Continuous monitoring of system status
- **Emergency Response**: Automated handling of critical conditions

### Core Components
- **VariableManager**: Advanced variable operations and container management
- **AlarmManager**: Comprehensive alarm handling and event management
- **DataLogger**: Robust data logging with CSV export capabilities
- **XmlCopyReplaceEngine**: Schema-aware XML processing engine

## 🛠️ Installation

1. **Prerequisites**:
   - ZENON COPADATA software platform (v7.60 or later)
   - Visual Studio Developer Tools for ZENON
   - .NET Framework 4.8

2. **Build the Add-in**:
   ```bash
   # Open the solution in Visual Studio
   # Build the project in Release mode
   # The add-in will be packaged as MyZenonAddIn.scadaAddIn
   ```

3. **Install in ZENON**:
   - Copy the `.scadaAddIn` file to your ZENON add-ins directory
   - Restart ZENON Editor or Runtime
   - The add-in will appear in the Tools menu

## 📋 Usage

### Copy & Replace Wizard

1. **Launch the Wizard**:
   - Open ZENON Editor
   - Go to Tools → Add-ins → "ZENON Copy & Replace Wizard"

2. **Select Source Objects**:
   - Choose object type (Variables, Screens, Functions, etc.)
   - Filter and select objects to copy
   - Use "Select All" for batch operations

3. **Configure Replacement Rules**:
   - Add search and replace patterns
   - Support for regex expressions
   - Import/export rule sets for reuse

4. **Configure Target Settings**:
   - Set target prefix for new object names
   - Choose to preserve object structure
   - Enable/disable GUID regeneration

5. **Preview and Execute**:
   - Generate preview to see changes
   - Review the processed XML
   - Execute the copy operation

### Background Service Features

The service automatically starts when ZENON Runtime begins and provides:

- **Critical Variable Monitoring**: Monitors system-critical variables
- **Alarm Statistics**: Tracks alarm counts and generates reports
- **Data Logging**: Logs important variables at configurable intervals
- **System Health Checks**: Periodic health monitoring

## 🔧 Configuration

### Critical Variables
Define critical variables to monitor in `ProjectServiceExtension.cs`:
```csharp
var criticalVariables = new[]
{
    "EmergencyStop",
    "SafetySystem",
    "CommunicationStatus",
    "PowerStatus"
};
```

### Data Logging Variables
Configure variables for periodic logging:
```csharp
var loggingVariables = new[]
{
    "Production_Count",
    "Temperature_Reactor1",
    "Pressure_MainLine"
};
```

### Replacement Rules
Create custom replacement rules programmatically:
```csharp
_copyEngine.AddReplacementRule(@"Motor_(\d+)", "NewMotor_$1");
_copyEngine.AddReplacementRule("OldPrefix_", "NewPrefix_");
```

## 📊 Data Export

### CSV Export
Export logged data to CSV format:
```csharp
var success = dataLogger.ExportToCsv(
    "VariableName", 
    startTime, 
    endTime, 
    @"C:\Exports\data.csv"
);
```

### XML Export
Export ZENON objects to XML:
```csharp
var xmlDoc = copyEngine.ExportObjectsToXml(
    ZenonObjectType.Variables,
    variable => variable.Name.StartsWith("Production_")
);
```

## 🔍 Logging and Monitoring

The add-in uses NLog for comprehensive logging:
- **Info Level**: General operational information
- **Debug Level**: Detailed debugging information
- **Warn Level**: Warning conditions
- **Error Level**: Error conditions and exceptions

Log files are stored in:
- Service logs: `%AppData%\MyZenonAddIn\logs\`
- Data logs: `%AppData%\MyZenonAddIn\DataLogs\`

## 🚨 Safety Features

### XML Schema Preservation
- Validates XML against ZENON schema before processing
- Maintains namespace and version compatibility
- Preserves object relationships and references

### Error Handling
- Comprehensive exception handling throughout
- Graceful degradation on errors
- Automatic cleanup of resources

### Data Integrity
- Atomic operations for copy/replace
- Backup recommendations before major operations
- Validation of critical system states

## 🤝 API Integration

### Variable Operations
```csharp
var variableManager = new VariableManager(project);

// Read variable value
var value = variableManager.ReadVariableValue("MyVariable");

// Write variable value (if writable)
bool success = variableManager.WriteVariableValue("MyVariable", 42);

// Create monitoring container
variableManager.CreateVariableContainer("MyContainer", variableNames);
```

### Alarm Management
```csharp
var alarmManager = new AlarmManager(project);

// Subscribe to alarm events
alarmManager.AlarmOccurred += OnAlarmOccurred;

// Create custom alarm
alarmManager.CreateCustomAlarm("Custom message", AlarmSeverity.High, "MyArea");

// Get alarm statistics
var stats = alarmManager.GetAlarmStatistics();
```

## 📈 Performance Considerations

- **Memory Usage**: Efficient memory management with proper disposal
- **Threading**: Non-blocking operations using Task Parallel Library
- **Resource Cleanup**: Automatic cleanup of ZENON containers and connections
- **Logging**: Configurable log levels to manage disk usage

## 🔒 Security

- **Input Validation**: All user inputs are validated
- **XML Injection Prevention**: Safe XML processing practices
- **Resource Limits**: Prevents resource exhaustion
- **Access Control**: Respects ZENON security settings

## 🐛 Troubleshooting

### Common Issues

1. **"No project context available"**
   - Ensure ZENON project is open
   - Check ZENON version compatibility

2. **"XML does not conform to schema"**
   - Verify XML structure
   - Check namespace declarations

3. **"Variable not found"**
   - Verify variable names
   - Check variable accessibility

### Debug Mode
Enable debug logging in `nlog.config`:
```xml
<logger name="*" minlevel="Debug" writeTo="fileTarget" />
```

## 📄 License

This project is provided as a sample/educational implementation. Modify according to your specific requirements and organizational policies.

## 🤝 Contributing

This is a demonstration project. For production use:
1. Review and adapt code for your specific ZENON version
2. Add comprehensive unit tests
3. Implement organization-specific security requirements
4. Add localization if needed

## 📞 Support

For ZENON-specific issues, consult:
- COPA-DATA documentation
- ZENON community forums
- Official COPA-DATA support channels

---

**Note**: This add-in is designed as a comprehensive example of ZENON add-in development. Always test thoroughly in a development environment before deploying to production systems.