using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using Scada.AddIn.Contracts;
using Scada.AddIn.Contracts.Variable;

namespace MyZenonAddIn.Core
{
    /// <summary>
    /// Manages variable operations in ZENON
    /// </summary>
    public class VariableManager
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();
        private readonly IProject _project;
        private readonly Dictionary<string, IOnlineVariableContainer> _containers;

        public VariableManager(IProject project)
        {
            _project = project ?? throw new ArgumentNullException(nameof(project));
            _containers = new Dictionary<string, IOnlineVariableContainer>();
        }

        /// <summary>
        /// Creates an online variable container for monitoring variables
        /// </summary>
        /// <param name="containerName">Name of the container</param>
        /// <param name="variableNames">List of variable names to monitor</param>
        /// <returns>True if successful</returns>
        public bool CreateVariableContainer(string containerName, IEnumerable<string> variableNames)
        {
            try
            {
                Logger.Info($"Creating variable container: {containerName}");

                // Remove existing container if it exists
                if (_containers.ContainsKey(containerName))
                {
                    RemoveVariableContainer(containerName);
                }

                // Delete any existing container with the same name
                _project.OnlineVariableContainerCollection.Delete(containerName);

                // Create new container
                var container = _project.OnlineVariableContainerCollection.Create(containerName);
                if (container == null)
                {
                    Logger.Error($"Failed to create container: {containerName}");
                    return false;
                }

                // Add variables to container
                var validVariables = variableNames.Where(name => _project.VariableCollection[name] != null).ToArray();
                if (validVariables.Any())
                {
                    container.AddVariable(validVariables);
                    container.Activate();
                    _containers[containerName] = container;
                    
                    Logger.Info($"Successfully created container '{containerName}' with {validVariables.Length} variables");
                    return true;
                }
                else
                {
                    Logger.Warn($"No valid variables found for container: {containerName}");
                    _project.OnlineVariableContainerCollection.Delete(containerName);
                    return false;
                }
            }
            catch (Exception ex)
            {
                Logger.Error(ex, $"Error creating variable container: {containerName}");
                return false;
            }
        }

        /// <summary>
        /// Removes a variable container
        /// </summary>
        /// <param name="containerName">Name of the container to remove</param>
        public void RemoveVariableContainer(string containerName)
        {
            try
            {
                if (_containers.ContainsKey(containerName))
                {
                    var container = _containers[containerName];
                    container?.Deactivate();
                    _containers.Remove(containerName);
                }

                _project.OnlineVariableContainerCollection.Delete(containerName);
                Logger.Info($"Removed variable container: {containerName}");
            }
            catch (Exception ex)
            {
                Logger.Error(ex, $"Error removing variable container: {containerName}");
            }
        }

        /// <summary>
        /// Reads the current value of a variable
        /// </summary>
        /// <param name="variableName">Name of the variable</param>
        /// <param name="valuePosition">Position of the value (default: 0)</param>
        /// <returns>Variable value or null if not found</returns>
        public object ReadVariableValue(string variableName, int valuePosition = 0)
        {
            try
            {
                var variable = _project.VariableCollection[variableName];
                if (variable == null)
                {
                    Logger.Warn($"Variable not found: {variableName}");
                    return null;
                }

                var value = variable.GetValue(valuePosition);
                Logger.Debug($"Read variable '{variableName}': {value}");
                return value;
            }
            catch (Exception ex)
            {
                Logger.Error(ex, $"Error reading variable: {variableName}");
                return null;
            }
        }

        /// <summary>
        /// Writes a value to a variable
        /// </summary>
        /// <param name="variableName">Name of the variable</param>
        /// <param name="value">Value to write</param>
        /// <param name="valuePosition">Position of the value (default: 0)</param>
        /// <returns>True if successful</returns>
        public bool WriteVariableValue(string variableName, object value, int valuePosition = 0)
        {
            try
            {
                var variable = _project.VariableCollection[variableName];
                if (variable == null)
                {
                    Logger.Warn($"Variable not found: {variableName}");
                    return false;
                }

                // Check if variable is writable
                var isWritable = (bool)variable.GetDynamicProperty("InOut");
                if (!isWritable)
                {
                    Logger.Warn($"Variable '{variableName}' is read-only");
                    return false;
                }

                variable.SetValue(valuePosition, value);
                Logger.Info($"Successfully wrote value '{value}' to variable '{variableName}'");
                return true;
            }
            catch (Exception ex)
            {
                Logger.Error(ex, $"Error writing to variable '{variableName}': {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Gets all variables in the project
        /// </summary>
        /// <returns>Collection of variables</returns>
        public IEnumerable<IVariable> GetAllVariables()
        {
            try
            {
                return _project.VariableCollection.Cast<IVariable>();
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Error getting all variables");
                return Enumerable.Empty<IVariable>();
            }
        }

        /// <summary>
        /// Gets variables by filter criteria
        /// </summary>
        /// <param name="nameFilter">Filter by name (supports wildcards)</param>
        /// <param name="dataTypeFilter">Filter by data type</param>
        /// <returns>Filtered collection of variables</returns>
        public IEnumerable<IVariable> GetFilteredVariables(string nameFilter = null, string dataTypeFilter = null)
        {
            try
            {
                var variables = GetAllVariables();

                if (!string.IsNullOrEmpty(nameFilter))
                {
                    var pattern = nameFilter.Replace("*", ".*").Replace("?", ".");
                    variables = variables.Where(v => System.Text.RegularExpressions.Regex.IsMatch(v.Name, pattern, System.Text.RegularExpressions.RegexOptions.IgnoreCase));
                }

                if (!string.IsNullOrEmpty(dataTypeFilter))
                {
                    variables = variables.Where(v => v.DataType.ToString().Equals(dataTypeFilter, StringComparison.OrdinalIgnoreCase));
                }

                return variables;
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Error filtering variables");
                return Enumerable.Empty<IVariable>();
            }
        }

        /// <summary>
        /// Cleanup all containers
        /// </summary>
        public void Cleanup()
        {
            Logger.Info("Cleaning up variable manager");
            
            foreach (var containerName in _containers.Keys.ToList())
            {
                RemoveVariableContainer(containerName);
            }
        }
    }
}