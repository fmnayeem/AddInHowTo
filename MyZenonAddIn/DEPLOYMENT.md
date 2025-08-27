# MyZenonAddIn Deployment Guide

## Prerequisites

1. **ZENON COPADATA Software Platform**
   - ZENON v7.60 or later
   - ZENON Editor and Runtime components

2. **Development Environment**
   - Visual Studio 2019/2022 with .NET Framework 4.8
   - COPA-DATA SCADA Add-In Developer Tools for Visual Studio
   - NLog 4.4.10 (included via NuGet)

## Building the Add-In

### Method 1: Visual Studio
1. Open `HowTo.sln` in Visual Studio
2. Select the `MyZenonAddIn` project
3. Build in **Release** configuration
4. The add-in will be packaged automatically by ZENON build tools

### Method 2: Command Line
1. Open Developer Command Prompt for Visual Studio
2. Navigate to the project directory
3. Run: `msbuild MyZenonAddIn.csproj /p:Configuration=Release`

### Method 3: Batch Script
1. Double-click `build.bat` in the project directory
2. Follow the on-screen instructions

## Installation

### Automatic Installation (Recommended)
1. Locate the generated `.scadaAddIn` file in `bin\Release\`
2. Double-click the file to install via ZENON Add-In Manager
3. Restart ZENON Editor/Runtime if prompted

### Manual Installation
1. Copy the `.scadaAddIn` file to:
   - `%ProgramData%\COPA-DATA\AddIns\` (system-wide)
   - `%AppData%\COPA-DATA\AddIns\` (user-specific)
2. Restart ZENON Editor/Runtime

## Configuration

### Initial Setup
1. Open ZENON Editor
2. Go to **Tools** → **Add-Ins** → **My ZENON AddIn**
3. The add-in will create necessary directories and configuration files

### Service Configuration
The service extension starts automatically with ZENON Runtime. To configure:

1. **Critical Variables**: Edit `ProjectServiceExtension.cs` lines 145-152
2. **Logging Variables**: Edit `ProjectServiceExtension.cs` lines 175-182
3. **Monitoring Intervals**: Adjust timing in `PeriodicSystemMonitoring()` method

### Logging Configuration
Edit `nlog.config` to customize logging:
```xml
<!-- Change log level -->
<logger name="*" minlevel="Info" writeTo="fileTarget" />

<!-- Change log file location -->
<target xsi:type="File" name="fileTarget" 
        fileName="${basedir}/logs/MyZenonAddIn.log" />
```

## Verification

### Wizard Functionality
1. Open ZENON Editor with a project containing variables
2. Go to **Tools** → **Add-Ins** → **ZENON Copy & Replace Wizard**
3. Follow the wizard steps to test copy functionality

### Service Functionality
1. Start ZENON Runtime
2. Check log files in `%AppData%\MyZenonAddIn\logs\`
3. Verify service startup messages

### Data Logging
1. Check data logs in `%AppData%\MyZenonAddIn\DataLogs\`
2. Verify CSV export functionality

## Troubleshooting

### Common Issues

#### "Add-in not found in Tools menu"
- **Solution**: Verify installation path and restart ZENON
- **Check**: ZENON version compatibility

#### "No project context available"
- **Solution**: Ensure a ZENON project is open
- **Check**: Project permissions and accessibility

#### "Schema validation failed"
- **Solution**: Verify XML structure and ZENON version
- **Check**: Namespace declarations in exported XML

#### "Variable not found" errors
- **Solution**: Check variable names and accessibility
- **Configuration**: Update variable lists in service configuration

### Debug Mode
1. Edit `nlog.config`:
   ```xml
   <logger name="*" minlevel="Debug" writeTo="fileTarget" />
   ```
2. Restart ZENON
3. Check detailed logs for debugging information

### Performance Issues
1. **High Memory Usage**: Reduce monitoring variables count
2. **Slow Response**: Increase monitoring intervals
3. **Large Log Files**: Enable log rotation in `nlog.config`

## Security Considerations

### File Permissions
- Ensure ZENON service account has write access to log directories
- Restrict access to configuration files if containing sensitive data

### Network Access
- The add-in operates locally - no network access required
- Data logging files should be secured according to organizational policies

### ZENON Permissions
- Users need appropriate ZENON permissions to:
  - Create/modify variables
  - Access alarm systems
  - Export project data

## Maintenance

### Regular Tasks
1. **Log Cleanup**: Monitor log file sizes and archive old files
2. **Configuration Review**: Periodically review monitored variables
3. **Performance Monitoring**: Check add-in impact on ZENON performance

### Updates
1. Stop ZENON services
2. Uninstall old version via Add-In Manager
3. Install new version
4. Restart ZENON services
5. Verify configuration migration

## Support and Documentation

### Log Files Locations
- **Service Logs**: `%AppData%\MyZenonAddIn\logs\MyZenonAddIn.log`
- **Data Logs**: `%AppData%\MyZenonAddIn\DataLogs\`
- **ZENON Logs**: Check ZENON diagnosis viewer

### Performance Metrics
- Monitor CPU and memory usage during operation
- Check add-in startup time in logs
- Verify data logging rates match configuration

### Best Practices
1. **Test in Development**: Always test in non-production environment first
2. **Backup Projects**: Backup ZENON projects before major operations
3. **Monitor Resources**: Watch system resources during operation
4. **Document Changes**: Maintain records of configuration changes

---

For additional support, consult:
- COPA-DATA documentation
- ZENON community forums
- This add-in's README.md file