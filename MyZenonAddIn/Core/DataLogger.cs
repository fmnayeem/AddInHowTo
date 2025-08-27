using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using NLog;
using Scada.AddIn.Contracts;
using Scada.AddIn.Contracts.Variable;

namespace MyZenonAddIn.Core
{
    /// <summary>
    /// Handles data logging functionality for ZENON variables
    /// </summary>
    public class DataLogger
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();
        private readonly IProject _project;
        private readonly string _logDirectory;
        private readonly object _lockObject = new object();
        private readonly Dictionary<string, StreamWriter> _logFiles;
        private readonly Timer _flushTimer;

        public DataLogger(IProject project, string logDirectory = null)
        {
            _project = project ?? throw new ArgumentNullException(nameof(project));
            _logDirectory = logDirectory ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MyZenonAddIn", "DataLogs");
            _logFiles = new Dictionary<string, StreamWriter>();
            
            // Ensure log directory exists
            Directory.CreateDirectory(_logDirectory);
            
            // Setup flush timer (flush every 30 seconds)
            _flushTimer = new Timer(FlushAllLogs, null, TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(30));
            
            Logger.Info($"Data logger initialized. Log directory: {_logDirectory}");
        }

        /// <summary>
        /// Logs a single variable value
        /// </summary>
        /// <param name="variableName">Name of the variable</param>
        /// <param name="value">Value to log</param>
        /// <param name="timestamp">Timestamp (optional, uses current time if null)</param>
        /// <param name="quality">Data quality indicator</param>
        public void LogVariableValue(string variableName, object value, DateTime? timestamp = null, string quality = "GOOD")
        {
            try
            {
                var logTime = timestamp ?? DateTime.Now;
                var logEntry = FormatLogEntry(variableName, value, logTime, quality);
                
                WriteToLog(variableName, logEntry);
                
                Logger.Debug($"Logged value for variable '{variableName}': {value}");
            }
            catch (Exception ex)
            {
                Logger.Error(ex, $"Error logging variable value for '{variableName}': {ex.Message}");
            }
        }

        /// <summary>
        /// Logs multiple variable values at once
        /// </summary>
        /// <param name="variableValues">Dictionary of variable names and values</param>
        /// <param name="timestamp">Timestamp (optional, uses current time if null)</param>
        public void LogMultipleVariables(Dictionary<string, object> variableValues, DateTime? timestamp = null)
        {
            try
            {
                var logTime = timestamp ?? DateTime.Now;
                
                foreach (var kvp in variableValues)
                {
                    LogVariableValue(kvp.Key, kvp.Value, logTime);
                }
                
                Logger.Debug($"Logged values for {variableValues.Count} variables");
            }
            catch (Exception ex)
            {
                Logger.Error(ex, $"Error logging multiple variables: {ex.Message}");
            }
        }

        /// <summary>
        /// Logs all variables in a container
        /// </summary>
        /// <param name="containerName">Name of the variable container</param>
        public void LogContainerVariables(string containerName)
        {
            try
            {
                var container = _project.OnlineVariableContainerCollection[containerName];
                if (container == null)
                {
                    Logger.Warn($"Container '{containerName}' not found");
                    return;
                }

                var timestamp = DateTime.Now;
                var loggedCount = 0;

                // Get all variables in the container
                foreach (IVariable variable in container.GetVariables())
                {
                    try
                    {
                        var value = variable.GetValue(0);
                        LogVariableValue(variable.Name, value, timestamp);
                        loggedCount++;
                    }
                    catch (Exception ex)
                    {
                        Logger.Warn(ex, $"Failed to log variable '{variable.Name}' from container '{containerName}'");
                    }
                }

                Logger.Info($"Logged {loggedCount} variables from container '{containerName}'");
            }
            catch (Exception ex)
            {
                Logger.Error(ex, $"Error logging container variables for '{containerName}': {ex.Message}");
            }
        }

        /// <summary>
        /// Starts periodic logging for specified variables
        /// </summary>
        /// <param name="variableNames">List of variable names to log</param>
        /// <param name="intervalSeconds">Logging interval in seconds</param>
        /// <returns>Task representing the logging operation</returns>
        public Task StartPeriodicLogging(IEnumerable<string> variableNames, int intervalSeconds = 60)
        {
            return Task.Run(async () =>
            {
                try
                {
                    Logger.Info($"Starting periodic logging for {variableNames.Count()} variables every {intervalSeconds} seconds");
                    
                    var variables = variableNames.Where(name => _project.VariableCollection[name] != null).ToList();
                    
                    while (true)
                    {
                        var timestamp = DateTime.Now;
                        var variableValues = new Dictionary<string, object>();
                        
                        foreach (var variableName in variables)
                        {
                            try
                            {
                                var variable = _project.VariableCollection[variableName];
                                var value = variable.GetValue(0);
                                variableValues[variableName] = value;
                            }
                            catch (Exception ex)
                            {
                                Logger.Warn(ex, $"Failed to read variable '{variableName}' during periodic logging");
                            }
                        }
                        
                        LogMultipleVariables(variableValues, timestamp);
                        
                        await Task.Delay(TimeSpan.FromSeconds(intervalSeconds));
                    }
                }
                catch (Exception ex)
                {
                    Logger.Error(ex, "Error in periodic logging task");
                }
            });
        }

        /// <summary>
        /// Exports logged data to CSV format
        /// </summary>
        /// <param name="variableName">Variable name to export</param>
        /// <param name="startTime">Start time for export</param>
        /// <param name="endTime">End time for export</param>
        /// <param name="outputPath">Output file path</param>
        /// <returns>True if successful</returns>
        public bool ExportToCsv(string variableName, DateTime startTime, DateTime endTime, string outputPath)
        {
            try
            {
                Logger.Info($"Exporting data for variable '{variableName}' from {startTime} to {endTime}");
                
                var logFilePath = GetLogFilePath(variableName);
                if (!File.Exists(logFilePath))
                {
                    Logger.Warn($"Log file not found for variable '{variableName}'");
                    return false;
                }

                var csvLines = new List<string> { "Timestamp,Variable,Value,Quality" };
                
                using (var reader = new StreamReader(logFilePath))
                {
                    string line;
                    while ((line = reader.ReadLine()) != null)
                    {
                        if (TryParseLogEntry(line, out var timestamp, out var variable, out var value, out var quality))
                        {
                            if (timestamp >= startTime && timestamp <= endTime)
                            {
                                csvLines.Add($"{timestamp:yyyy-MM-dd HH:mm:ss.fff},{variable},{value},{quality}");
                            }
                        }
                    }
                }

                File.WriteAllLines(outputPath, csvLines);
                Logger.Info($"Successfully exported {csvLines.Count - 1} records to '{outputPath}'");
                return true;
            }
            catch (Exception ex)
            {
                Logger.Error(ex, $"Error exporting data to CSV: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Gets logging statistics for a variable
        /// </summary>
        /// <param name="variableName">Variable name</param>
        /// <returns>Logging statistics</returns>
        public LoggingStatistics GetLoggingStatistics(string variableName)
        {
            try
            {
                var stats = new LoggingStatistics { VariableName = variableName };
                var logFilePath = GetLogFilePath(variableName);
                
                if (!File.Exists(logFilePath))
                {
                    return stats;
                }

                using (var reader = new StreamReader(logFilePath))
                {
                    string line;
                    DateTime? firstTimestamp = null, lastTimestamp = null;
                    
                    while ((line = reader.ReadLine()) != null)
                    {
                        if (TryParseLogEntry(line, out var timestamp, out _, out _, out _))
                        {
                            stats.TotalEntries++;
                            
                            if (!firstTimestamp.HasValue)
                                firstTimestamp = timestamp;
                            
                            lastTimestamp = timestamp;
                        }
                    }
                    
                    stats.FirstLogEntry = firstTimestamp;
                    stats.LastLogEntry = lastTimestamp;
                    
                    if (firstTimestamp.HasValue && lastTimestamp.HasValue)
                    {
                        stats.LoggingDuration = lastTimestamp.Value - firstTimestamp.Value;
                    }
                }

                var fileInfo = new FileInfo(logFilePath);
                stats.FileSizeBytes = fileInfo.Length;
                
                return stats;
            }
            catch (Exception ex)
            {
                Logger.Error(ex, $"Error getting logging statistics for '{variableName}': {ex.Message}");
                return new LoggingStatistics { VariableName = variableName };
            }
        }

        private void WriteToLog(string variableName, string logEntry)
        {
            lock (_lockObject)
            {
                try
                {
                    if (!_logFiles.ContainsKey(variableName))
                    {
                        var logFilePath = GetLogFilePath(variableName);
                        var writer = new StreamWriter(logFilePath, append: true, Encoding.UTF8);
                        _logFiles[variableName] = writer;
                    }

                    _logFiles[variableName].WriteLine(logEntry);
                }
                catch (Exception ex)
                {
                    Logger.Error(ex, $"Error writing to log file for variable '{variableName}'");
                }
            }
        }

        private string GetLogFilePath(string variableName)
        {
            var safeFileName = string.Join("_", variableName.Split(Path.GetInvalidFileNameChars()));
            var today = DateTime.Now.ToString("yyyy-MM-dd");
            return Path.Combine(_logDirectory, $"{safeFileName}_{today}.log");
        }

        private string FormatLogEntry(string variableName, object value, DateTime timestamp, string quality)
        {
            return $"{timestamp:yyyy-MM-dd HH:mm:ss.fff}\t{variableName}\t{value}\t{quality}";
        }

        private bool TryParseLogEntry(string logLine, out DateTime timestamp, out string variableName, out string value, out string quality)
        {
            timestamp = DateTime.MinValue;
            variableName = null;
            value = null;
            quality = null;

            try
            {
                var parts = logLine.Split('\t');
                if (parts.Length >= 4)
                {
                    timestamp = DateTime.Parse(parts[0]);
                    variableName = parts[1];
                    value = parts[2];
                    quality = parts[3];
                    return true;
                }
            }
            catch
            {
                // Ignore parsing errors
            }

            return false;
        }

        private void FlushAllLogs(object state)
        {
            lock (_lockObject)
            {
                foreach (var writer in _logFiles.Values)
                {
                    try
                    {
                        writer.Flush();
                    }
                    catch (Exception ex)
                    {
                        Logger.Warn(ex, "Error flushing log file");
                    }
                }
            }
        }

        /// <summary>
        /// Cleanup and dispose resources
        /// </summary>
        public void Dispose()
        {
            try
            {
                Logger.Info("Disposing data logger");
                
                _flushTimer?.Dispose();
                
                lock (_lockObject)
                {
                    foreach (var writer in _logFiles.Values)
                    {
                        try
                        {
                            writer.Flush();
                            writer.Dispose();
                        }
                        catch (Exception ex)
                        {
                            Logger.Warn(ex, "Error disposing log file writer");
                        }
                    }
                    _logFiles.Clear();
                }
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Error disposing data logger");
            }
        }
    }

    /// <summary>
    /// Logging statistics class
    /// </summary>
    public class LoggingStatistics
    {
        public string VariableName { get; set; }
        public int TotalEntries { get; set; }
        public DateTime? FirstLogEntry { get; set; }
        public DateTime? LastLogEntry { get; set; }
        public TimeSpan LoggingDuration { get; set; }
        public long FileSizeBytes { get; set; }
    }

    /// <summary>
    /// Simple timer class for .NET Framework compatibility
    /// </summary>
    public class Timer : IDisposable
    {
        private readonly System.Threading.Timer _timer;

        public Timer(TimerCallback callback, object state, TimeSpan dueTime, TimeSpan period)
        {
            _timer = new System.Threading.Timer(callback, state, dueTime, period);
        }

        public void Dispose()
        {
            _timer?.Dispose();
        }
    }
}