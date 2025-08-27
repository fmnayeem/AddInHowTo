using System;
using System.Threading.Tasks;
using NLog;
using Scada.AddIn.Contracts;
using AddInSampleLibrary;
using MyZenonAddIn.Core;

namespace MyZenonAddIn
{
    /// <summary>
    /// ZENON Service Extension - Provides background services for the add-in
    /// </summary>
    [AddInExtension("My ZENON Service", "Background service providing variable monitoring, alarm management, and data logging")]
    public class ProjectServiceExtension : IProjectServiceExtension
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();
        private IProject _project;
        private VariableManager _variableManager;
        private AlarmManager _alarmManager;
        private DataLogger _dataLogger;
        private bool _isRunning;

        public void Start(IProject context, IBehavior behavior)
        {
            try
            {
                Logger.Info("Starting My ZENON Service Extension");

                _project = context;

                if (_project == null)
                {
                    Logger.Error("No project context available. Service cannot be started.");
                    return;
                }

                // Initialize managers
                _variableManager = new VariableManager(_project);
                _alarmManager = new AlarmManager(_project);
                _dataLogger = new DataLogger(_project);

                // Setup alarm event handlers
                _alarmManager.AlarmOccurred += OnAlarmOccurred;
                _alarmManager.AlarmAcknowledged += OnAlarmAcknowledged;

                // Initialize alarm monitoring
                _alarmManager.InitializeAlarmMonitoring();

                // Start background monitoring tasks
                StartBackgroundTasks();

                _isRunning = true;
                Logger.Info("My ZENON Service Extension started successfully");
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Error starting My ZENON Service Extension");
                throw;
            }
        }

        public void Stop()
        {
            try
            {
                Logger.Info("Stopping My ZENON Service Extension");

                _isRunning = false;

                // Cleanup managers
                _variableManager?.Cleanup();
                _alarmManager?.Cleanup();
                _dataLogger?.Dispose();

                // Unsubscribe from events
                if (_alarmManager != null)
                {
                    _alarmManager.AlarmOccurred -= OnAlarmOccurred;
                    _alarmManager.AlarmAcknowledged -= OnAlarmAcknowledged;
                }

                Logger.Info("My ZENON Service Extension stopped successfully");
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Error stopping My ZENON Service Extension");
            }
        }

        private void StartBackgroundTasks()
        {
            try
            {
                Logger.Info("Starting background monitoring tasks");

                // Start periodic system monitoring
                Task.Run(async () => await PeriodicSystemMonitoring());

                // Start variable monitoring for critical variables
                StartCriticalVariableMonitoring();

                // Start data logging for important variables
                StartDataLogging();

                Logger.Info("Background tasks started successfully");
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Error starting background tasks");
            }
        }

        private async Task PeriodicSystemMonitoring()
        {
            try
            {
                Logger.Debug("Starting periodic system monitoring");

                while (_isRunning)
                {
                    try
                    {
                        // Monitor system health
                        await MonitorSystemHealth();

                        // Monitor alarm statistics
                        MonitorAlarmStatistics();

                        // Log system status
                        LogSystemStatus();

                        // Wait for next cycle (5 minutes)
                        await Task.Delay(TimeSpan.FromMinutes(5));
                    }
                    catch (Exception ex)
                    {
                        Logger.Error(ex, "Error in periodic system monitoring cycle");
                        
                        // Wait before retrying to avoid rapid error loops
                        await Task.Delay(TimeSpan.FromMinutes(1));
                    }
                }

                Logger.Debug("Periodic system monitoring stopped");
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Error in periodic system monitoring task");
            }
        }

        private async Task MonitorSystemHealth()
        {
            try
            {
                // Check if project is still available
                if (_project == null)
                {
                    Logger.Warn("Project context lost during monitoring");
                    return;
                }

                // Monitor variable collection health
                var variableCount = _project.VariableCollection.Count;
                Logger.Debug($"System health check: {variableCount} variables in project");

                // Check for any critical system variables
                var criticalVariables = new[] { "SystemStatus", "CommunicationStatus", "AlarmStatus" };
                
                foreach (var variableName in criticalVariables)
                {
                    var variable = _project.VariableCollection[variableName];
                    if (variable != null)
                    {
                        var value = _variableManager.ReadVariableValue(variableName);
                        Logger.Debug($"Critical variable '{variableName}': {value}");

                        // Check for critical conditions
                        if (IsVariableInCriticalState(variableName, value))
                        {
                            await HandleCriticalVariableState(variableName, value);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Error monitoring system health");
            }
        }

        private void MonitorAlarmStatistics()
        {
            try
            {
                var stats = _alarmManager.GetAlarmStatistics();
                
                Logger.Debug($"Alarm Statistics - Total: {stats.TotalActiveAlarms}, " +
                           $"Unacknowledged: {stats.UnacknowledgedAlarms}, " +
                           $"Critical: {stats.CriticalAlarms}");

                // Check for alarm flood conditions
                if (stats.TotalActiveAlarms > 100)
                {
                    Logger.Warn($"High alarm count detected: {stats.TotalActiveAlarms} active alarms");
                    _alarmManager.CreateCustomAlarm(
                        $"High alarm count: {stats.TotalActiveAlarms} active alarms", 
                        AlarmSeverity.High, 
                        "System");
                }

                // Check for unacknowledged critical alarms
                if (stats.CriticalAlarms > 0)
                {
                    Logger.Warn($"Critical alarms present: {stats.CriticalAlarms} unacknowledged");
                }
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Error monitoring alarm statistics");
            }
        }

        private void LogSystemStatus()
        {
            try
            {
                var statusInfo = new
                {
                    Timestamp = DateTime.Now,
                    ServiceRunning = _isRunning,
                    ProjectAvailable = _project != null,
                    VariableCount = _project?.VariableCollection.Count ?? 0,
                    AlarmStats = _alarmManager?.GetAlarmStatistics()
                };

                Logger.Info($"System Status: {statusInfo}");

                // Log to data logger as well
                _dataLogger?.LogVariableValue("SystemStatus_ServiceRunning", _isRunning);
                _dataLogger?.LogVariableValue("SystemStatus_ProjectAvailable", _project != null);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Error logging system status");
            }
        }

        private void StartCriticalVariableMonitoring()
        {
            try
            {
                Logger.Info("Starting critical variable monitoring");

                // Define critical variables to monitor
                var criticalVariables = new[]
                {
                    "EmergencyStop",
                    "SafetySystem",
                    "CommunicationStatus",
                    "PowerStatus",
                    "TemperatureAlarm",
                    "PressureAlarm"
                };

                // Create online container for critical variables
                var containerName = "CriticalVariables_" + Guid.NewGuid().ToString("N")[..8];
                var existingVariables = criticalVariables.Where(name => _project.VariableCollection[name] != null);

                if (existingVariables.Any())
                {
                    _variableManager.CreateVariableContainer(containerName, existingVariables);
                    Logger.Info($"Created critical variable container with {existingVariables.Count()} variables");
                }
                else
                {
                    Logger.Info("No critical variables found in project");
                }
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Error starting critical variable monitoring");
            }
        }

        private void StartDataLogging()
        {
            try
            {
                Logger.Info("Starting data logging for key variables");

                // Define variables to log periodically
                var loggingVariables = new[]
                {
                    "Production_Count",
                    "Temperature_Reactor1",
                    "Pressure_MainLine",
                    "Flow_Rate",
                    "Quality_Index",
                    "Energy_Consumption"
                };

                var existingVariables = loggingVariables.Where(name => _project.VariableCollection[name] != null);

                if (existingVariables.Any())
                {
                    // Start periodic logging every 60 seconds
                    Task.Run(() => _dataLogger.StartPeriodicLogging(existingVariables, 60));
                    Logger.Info($"Started periodic logging for {existingVariables.Count()} variables");
                }
                else
                {
                    Logger.Info("No logging variables found in project");
                }
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Error starting data logging");
            }
        }

        private bool IsVariableInCriticalState(string variableName, object value)
        {
            try
            {
                // Define critical state conditions based on variable name and value
                switch (variableName.ToLower())
                {
                    case "systemstatus":
                        return value != null && !value.ToString().Equals("OK", StringComparison.OrdinalIgnoreCase);

                    case "communicationstatus":
                        return value != null && !value.ToString().Equals("Connected", StringComparison.OrdinalIgnoreCase);

                    case "alarmstatus":
                        return value != null && value.ToString().Equals("Critical", StringComparison.OrdinalIgnoreCase);

                    case "emergencystop":
                        return value != null && Convert.ToBoolean(value);

                    default:
                        return false;
                }
            }
            catch (Exception ex)
            {
                Logger.Error(ex, $"Error checking critical state for variable '{variableName}'");
                return false;
            }
        }

        private async Task HandleCriticalVariableState(string variableName, object value)
        {
            try
            {
                Logger.Warn($"Critical state detected for variable '{variableName}': {value}");

                // Create alarm for critical state
                _alarmManager.CreateCustomAlarm(
                    $"Critical state: {variableName} = {value}",
                    AlarmSeverity.Critical,
                    "SystemMonitoring");

                // Log the critical event
                _dataLogger.LogVariableValue($"Critical_{variableName}", value, DateTime.Now, "CRITICAL");

                // Additional actions based on variable type
                switch (variableName.ToLower())
                {
                    case "emergencystop":
                        await HandleEmergencyStop();
                        break;

                    case "communicationstatus":
                        await HandleCommunicationFailure();
                        break;

                    case "systemstatus":
                        await HandleSystemFailure();
                        break;
                }
            }
            catch (Exception ex)
            {
                Logger.Error(ex, $"Error handling critical state for variable '{variableName}'");
            }
        }

        private async Task HandleEmergencyStop()
        {
            try
            {
                Logger.Critical("Emergency stop condition detected!");

                // Create high-priority alarm
                _alarmManager.CreateCustomAlarm(
                    "EMERGENCY STOP ACTIVATED",
                    AlarmSeverity.Critical,
                    "Safety");

                // Log emergency event
                _dataLogger.LogVariableValue("EmergencyEvent", "EMERGENCY_STOP", DateTime.Now, "EMERGENCY");

                // Additional emergency procedures could be implemented here
                // such as shutting down non-critical systems, notifications, etc.
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Error handling emergency stop");
            }
        }

        private async Task HandleCommunicationFailure()
        {
            try
            {
                Logger.Error("Communication failure detected");

                _alarmManager.CreateCustomAlarm(
                    "Communication system failure",
                    AlarmSeverity.High,
                    "Communication");

                // Implement communication recovery procedures
                // This could include attempting to restart communication drivers,
                // switching to backup communication paths, etc.
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Error handling communication failure");
            }
        }

        private async Task HandleSystemFailure()
        {
            try
            {
                Logger.Error("System failure detected");

                _alarmManager.CreateCustomAlarm(
                    "System failure condition",
                    AlarmSeverity.High,
                    "System");

                // Implement system recovery procedures
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Error handling system failure");
            }
        }

        #region Event Handlers

        private void OnAlarmOccurred(object sender, AlarmEventArgs e)
        {
            try
            {
                Logger.Info($"Alarm occurred: {e.Message} (Severity: {e.Severity})");

                // Log alarm occurrence
                _dataLogger?.LogVariableValue($"Alarm_{e.AlarmId}", e.Message, e.Timestamp, "ALARM");

                // Handle high-priority alarms
                if (e.Severity >= AlarmSeverity.High)
                {
                    Logger.Warn($"High-priority alarm: {e.Message}");
                    
                    // Additional high-priority alarm handling
                    // This could include sending notifications, escalating to operators, etc.
                }
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Error handling alarm occurred event");
            }
        }

        private void OnAlarmAcknowledged(object sender, AlarmEventArgs e)
        {
            try
            {
                Logger.Info($"Alarm acknowledged: {e.AlarmId}");

                // Log alarm acknowledgment
                _dataLogger?.LogVariableValue($"AlarmAck_{e.AlarmId}", "ACKNOWLEDGED", e.Timestamp, "ACK");
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Error handling alarm acknowledged event");
            }
        }

        #endregion
    }
}