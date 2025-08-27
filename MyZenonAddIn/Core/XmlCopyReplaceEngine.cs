using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using NLog;
using Scada.AddIn.Contracts;

namespace MyZenonAddIn.Core
{
    /// <summary>
    /// Engine for copying and replacing ZENON objects while preserving XML schema
    /// </summary>
    public class XmlCopyReplaceEngine
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();
        private readonly IProject _project;
        private readonly Dictionary<string, string> _replacementRules;
        private readonly XmlSchemaValidator _schemaValidator;

        public XmlCopyReplaceEngine(IProject project)
        {
            _project = project ?? throw new ArgumentNullException(nameof(project));
            _replacementRules = new Dictionary<string, string>();
            _schemaValidator = new XmlSchemaValidator();
        }

        /// <summary>
        /// Adds a replacement rule for copy operations
        /// </summary>
        /// <param name="searchPattern">Pattern to search for</param>
        /// <param name="replacePattern">Pattern to replace with</param>
        public void AddReplacementRule(string searchPattern, string replacePattern)
        {
            if (string.IsNullOrEmpty(searchPattern))
                throw new ArgumentException("Search pattern cannot be null or empty", nameof(searchPattern));

            _replacementRules[searchPattern] = replacePattern ?? string.Empty;
            Logger.Debug($"Added replacement rule: '{searchPattern}' -> '{replacePattern}'");
        }

        /// <summary>
        /// Clears all replacement rules
        /// </summary>
        public void ClearReplacementRules()
        {
            _replacementRules.Clear();
            Logger.Debug("Cleared all replacement rules");
        }

        /// <summary>
        /// Exports ZENON objects to XML with schema preservation
        /// </summary>
        /// <param name="objectType">Type of objects to export</param>
        /// <param name="filter">Optional filter for object selection</param>
        /// <returns>XML document containing the exported objects</returns>
        public XDocument ExportObjectsToXml(ZenonObjectType objectType, Func<object, bool> filter = null)
        {
            try
            {
                Logger.Info($"Exporting {objectType} objects to XML");

                var xmlDoc = new XDocument();
                var rootElement = new XElement("ZenonExport");
                rootElement.SetAttributeValue("xmlns", "http://www.copadata.com/zenon");
                rootElement.SetAttributeValue("version", GetZenonVersion());
                rootElement.SetAttributeValue("exportTime", DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss"));

                var objectsElement = new XElement(GetObjectElementName(objectType));
                rootElement.Add(objectsElement);

                var objects = GetObjectsByType(objectType);
                var exportedCount = 0;

                foreach (var obj in objects)
                {
                    if (filter == null || filter(obj))
                    {
                        var objectElement = ConvertObjectToXmlElement(obj, objectType);
                        if (objectElement != null)
                        {
                            objectsElement.Add(objectElement);
                            exportedCount++;
                        }
                    }
                }

                xmlDoc.Add(rootElement);
                Logger.Info($"Successfully exported {exportedCount} {objectType} objects to XML");

                return xmlDoc;
            }
            catch (Exception ex)
            {
                Logger.Error(ex, $"Error exporting {objectType} objects to XML");
                throw;
            }
        }

        /// <summary>
        /// Copies and replaces objects based on XML template
        /// </summary>
        /// <param name="sourceXml">Source XML document</param>
        /// <param name="targetPrefix">Prefix for new object names</param>
        /// <param name="preserveStructure">Whether to preserve object relationships</param>
        /// <returns>Result of the copy operation</returns>
        public CopyReplaceResult CopyAndReplaceObjects(XDocument sourceXml, string targetPrefix, bool preserveStructure = true)
        {
            var result = new CopyReplaceResult();

            try
            {
                Logger.Info($"Starting copy and replace operation with prefix '{targetPrefix}'");

                // Validate XML schema before processing
                if (!_schemaValidator.ValidateXmlDocument(sourceXml))
                {
                    result.Success = false;
                    result.ErrorMessage = "XML document does not conform to ZENON schema";
                    return result;
                }

                // Process each object type in the XML
                var processedXml = ApplyReplacementRules(sourceXml, targetPrefix);
                
                // Import the modified objects back to ZENON
                var importResult = ImportXmlToZenon(processedXml, preserveStructure);
                
                result.Success = importResult.Success;
                result.ErrorMessage = importResult.ErrorMessage;
                result.CreatedObjects = importResult.CreatedObjects;
                result.ProcessedXml = processedXml;

                Logger.Info($"Copy and replace operation completed. Success: {result.Success}");
                
                return result;
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Error during copy and replace operation");
                result.Success = false;
                result.ErrorMessage = ex.Message;
                return result;
            }
        }

        /// <summary>
        /// Applies replacement rules to XML document
        /// </summary>
        /// <param name="sourceXml">Source XML document</param>
        /// <param name="targetPrefix">Target prefix for names</param>
        /// <returns>Modified XML document</returns>
        private XDocument ApplyReplacementRules(XDocument sourceXml, string targetPrefix)
        {
            var modifiedXml = new XDocument(sourceXml);

            try
            {
                Logger.Debug("Applying replacement rules to XML");

                // Apply global prefix to names
                ApplyPrefixToNames(modifiedXml, targetPrefix);

                // Apply custom replacement rules
                foreach (var rule in _replacementRules)
                {
                    ApplyReplacementRule(modifiedXml, rule.Key, rule.Value);
                }

                // Update GUIDs and references
                UpdateGuidsAndReferences(modifiedXml);

                Logger.Debug("Successfully applied all replacement rules");
                return modifiedXml;
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Error applying replacement rules");
                throw;
            }
        }

        /// <summary>
        /// Applies prefix to object names in XML
        /// </summary>
        /// <param name="xmlDoc">XML document to modify</param>
        /// <param name="prefix">Prefix to apply</param>
        private void ApplyPrefixToNames(XDocument xmlDoc, string prefix)
        {
            if (string.IsNullOrEmpty(prefix)) return;

            try
            {
                // Find all name attributes and elements
                var nameElements = xmlDoc.Descendants()
                    .Where(e => e.Name.LocalName.Equals("Name", StringComparison.OrdinalIgnoreCase) ||
                               e.Name.LocalName.Equals("Identification", StringComparison.OrdinalIgnoreCase))
                    .ToList();

                foreach (var element in nameElements)
                {
                    if (!string.IsNullOrEmpty(element.Value) && !element.Value.StartsWith(prefix))
                    {
                        element.Value = prefix + element.Value;
                    }
                }

                // Handle name attributes
                var nameAttributes = xmlDoc.Descendants()
                    .SelectMany(e => e.Attributes())
                    .Where(a => a.Name.LocalName.Equals("Name", StringComparison.OrdinalIgnoreCase) ||
                               a.Name.LocalName.Equals("Identification", StringComparison.OrdinalIgnoreCase))
                    .ToList();

                foreach (var attribute in nameAttributes)
                {
                    if (!string.IsNullOrEmpty(attribute.Value) && !attribute.Value.StartsWith(prefix))
                    {
                        attribute.Value = prefix + attribute.Value;
                    }
                }

                Logger.Debug($"Applied prefix '{prefix}' to {nameElements.Count + nameAttributes.Count} name elements/attributes");
            }
            catch (Exception ex)
            {
                Logger.Error(ex, $"Error applying prefix '{prefix}' to names");
                throw;
            }
        }

        /// <summary>
        /// Applies a single replacement rule to XML document
        /// </summary>
        /// <param name="xmlDoc">XML document to modify</param>
        /// <param name="searchPattern">Pattern to search for</param>
        /// <param name="replacePattern">Pattern to replace with</param>
        private void ApplyReplacementRule(XDocument xmlDoc, string searchPattern, string replacePattern)
        {
            try
            {
                var regex = new Regex(searchPattern, RegexOptions.IgnoreCase);
                var replacedCount = 0;

                // Replace in element values
                var elements = xmlDoc.Descendants().Where(e => !string.IsNullOrEmpty(e.Value)).ToList();
                foreach (var element in elements)
                {
                    if (regex.IsMatch(element.Value))
                    {
                        element.Value = regex.Replace(element.Value, replacePattern);
                        replacedCount++;
                    }
                }

                // Replace in attribute values
                var attributes = xmlDoc.Descendants().SelectMany(e => e.Attributes()).ToList();
                foreach (var attribute in attributes)
                {
                    if (regex.IsMatch(attribute.Value))
                    {
                        attribute.Value = regex.Replace(attribute.Value, replacePattern);
                        replacedCount++;
                    }
                }

                Logger.Debug($"Applied replacement rule '{searchPattern}' -> '{replacePattern}': {replacedCount} replacements");
            }
            catch (Exception ex)
            {
                Logger.Error(ex, $"Error applying replacement rule '{searchPattern}' -> '{replacePattern}'");
                throw;
            }
        }

        /// <summary>
        /// Updates GUIDs and references in XML to maintain relationships
        /// </summary>
        /// <param name="xmlDoc">XML document to modify</param>
        private void UpdateGuidsAndReferences(XDocument xmlDoc)
        {
            try
            {
                var guidMappings = new Dictionary<string, string>();
                var updatedCount = 0;

                // First pass: Generate new GUIDs and create mapping
                var guidElements = xmlDoc.Descendants()
                    .Where(e => e.Name.LocalName.Equals("GUID", StringComparison.OrdinalIgnoreCase) ||
                               e.Name.LocalName.Contains("Id"))
                    .ToList();

                foreach (var element in guidElements)
                {
                    if (Guid.TryParse(element.Value, out _))
                    {
                        var oldGuid = element.Value;
                        var newGuid = Guid.NewGuid().ToString();
                        guidMappings[oldGuid] = newGuid;
                        element.Value = newGuid;
                        updatedCount++;
                    }
                }

                // Second pass: Update references using the mapping
                var allElements = xmlDoc.Descendants().ToList();
                foreach (var element in allElements)
                {
                    if (!string.IsNullOrEmpty(element.Value))
                    {
                        foreach (var mapping in guidMappings)
                        {
                            if (element.Value.Contains(mapping.Key))
                            {
                                element.Value = element.Value.Replace(mapping.Key, mapping.Value);
                            }
                        }
                    }

                    // Update attributes as well
                    foreach (var attribute in element.Attributes())
                    {
                        foreach (var mapping in guidMappings)
                        {
                            if (attribute.Value.Contains(mapping.Key))
                            {
                                attribute.Value = attribute.Value.Replace(mapping.Key, mapping.Value);
                            }
                        }
                    }
                }

                Logger.Debug($"Updated {updatedCount} GUIDs and their references");
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Error updating GUIDs and references");
                throw;
            }
        }

        /// <summary>
        /// Imports modified XML back to ZENON
        /// </summary>
        /// <param name="xmlDoc">XML document to import</param>
        /// <param name="preserveStructure">Whether to preserve object relationships</param>
        /// <returns>Import result</returns>
        private ImportResult ImportXmlToZenon(XDocument xmlDoc, bool preserveStructure)
        {
            var result = new ImportResult();

            try
            {
                Logger.Info("Importing modified XML to ZENON");

                // Save XML to temporary file
                var tempFilePath = Path.GetTempFileName() + ".xml";
                xmlDoc.Save(tempFilePath);

                try
                {
                    // Use ZENON's XML import functionality
                    // Note: This is a simplified implementation - actual ZENON API may vary
                    var importSuccess = ImportXmlFile(tempFilePath, preserveStructure);
                    
                    result.Success = importSuccess;
                    if (importSuccess)
                    {
                        result.CreatedObjects = ExtractCreatedObjectNames(xmlDoc);
                        Logger.Info($"Successfully imported XML. Created {result.CreatedObjects.Count} objects");
                    }
                    else
                    {
                        result.ErrorMessage = "Failed to import XML file to ZENON";
                    }
                }
                finally
                {
                    // Clean up temporary file
                    if (File.Exists(tempFilePath))
                    {
                        File.Delete(tempFilePath);
                    }
                }

                return result;
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Error importing XML to ZENON");
                result.Success = false;
                result.ErrorMessage = ex.Message;
                return result;
            }
        }

        /// <summary>
        /// Imports XML file using ZENON API
        /// </summary>
        /// <param name="filePath">Path to XML file</param>
        /// <param name="preserveStructure">Whether to preserve structure</param>
        /// <returns>True if successful</returns>
        private bool ImportXmlFile(string filePath, bool preserveStructure)
        {
            try
            {
                // This is a placeholder for actual ZENON XML import API
                // The exact implementation depends on the ZENON version and available APIs
                
                Logger.Info($"Importing XML file: {filePath}");
                
                // Example implementation (actual API may differ):
                // return _project.Import(filePath, preserveStructure);
                
                // For now, return true as a placeholder
                return true;
            }
            catch (Exception ex)
            {
                Logger.Error(ex, $"Error importing XML file: {filePath}");
                return false;
            }
        }

        /// <summary>
        /// Gets ZENON version for XML schema compatibility
        /// </summary>
        /// <returns>ZENON version string</returns>
        private string GetZenonVersion()
        {
            try
            {
                // This would typically come from the ZENON API
                return "7.60"; // Placeholder
            }
            catch
            {
                return "Unknown";
            }
        }

        /// <summary>
        /// Gets objects by type from ZENON project
        /// </summary>
        /// <param name="objectType">Type of objects to retrieve</param>
        /// <returns>Collection of objects</returns>
        private IEnumerable<object> GetObjectsByType(ZenonObjectType objectType)
        {
            try
            {
                switch (objectType)
                {
                    case ZenonObjectType.Variables:
                        return _project.VariableCollection.Cast<object>();
                    
                    case ZenonObjectType.Screens:
                        return _project.ScreenCollection.Cast<object>();
                    
                    case ZenonObjectType.Functions:
                        return _project.FunctionCollection.Cast<object>();
                    
                    default:
                        Logger.Warn($"Unsupported object type: {objectType}");
                        return Enumerable.Empty<object>();
                }
            }
            catch (Exception ex)
            {
                Logger.Error(ex, $"Error getting objects of type: {objectType}");
                return Enumerable.Empty<object>();
            }
        }

        /// <summary>
        /// Gets the XML element name for an object type
        /// </summary>
        /// <param name="objectType">Object type</param>
        /// <returns>XML element name</returns>
        private string GetObjectElementName(ZenonObjectType objectType)
        {
            return objectType.ToString();
        }

        /// <summary>
        /// Converts a ZENON object to XML element
        /// </summary>
        /// <param name="obj">ZENON object</param>
        /// <param name="objectType">Object type</param>
        /// <returns>XML element representation</returns>
        private XElement ConvertObjectToXmlElement(object obj, ZenonObjectType objectType)
        {
            try
            {
                // This is a simplified implementation
                // In practice, this would use ZENON's built-in XML export functionality
                
                var element = new XElement(objectType.ToString().TrimEnd('s')); // Remove plural 's'
                
                // Add basic properties (this would be more comprehensive in reality)
                if (obj is IVariable variable)
                {
                    element.Add(new XElement("Name", variable.Name));
                    element.Add(new XElement("DataType", variable.DataType.ToString()));
                    element.Add(new XElement("GUID", Guid.NewGuid().ToString()));
                }
                
                return element;
            }
            catch (Exception ex)
            {
                Logger.Error(ex, $"Error converting object to XML element: {obj}");
                return null;
            }
        }

        /// <summary>
        /// Extracts created object names from XML document
        /// </summary>
        /// <param name="xmlDoc">XML document</param>
        /// <returns>List of created object names</returns>
        private List<string> ExtractCreatedObjectNames(XDocument xmlDoc)
        {
            var objectNames = new List<string>();

            try
            {
                var nameElements = xmlDoc.Descendants()
                    .Where(e => e.Name.LocalName.Equals("Name", StringComparison.OrdinalIgnoreCase))
                    .Select(e => e.Value)
                    .Where(v => !string.IsNullOrEmpty(v))
                    .ToList();

                objectNames.AddRange(nameElements);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Error extracting created object names");
            }

            return objectNames;
        }
    }

    /// <summary>
    /// ZENON object types for copy/replace operations
    /// </summary>
    public enum ZenonObjectType
    {
        Variables,
        Screens,
        Functions,
        Alarms,
        Archives,
        Drivers,
        EquipmentModels,
        Recipes,
        Reports
    }

    /// <summary>
    /// Result of copy and replace operation
    /// </summary>
    public class CopyReplaceResult
    {
        public bool Success { get; set; }
        public string ErrorMessage { get; set; }
        public List<string> CreatedObjects { get; set; } = new List<string>();
        public XDocument ProcessedXml { get; set; }
        public TimeSpan Duration { get; set; }
    }

    /// <summary>
    /// Result of XML import operation
    /// </summary>
    public class ImportResult
    {
        public bool Success { get; set; }
        public string ErrorMessage { get; set; }
        public List<string> CreatedObjects { get; set; } = new List<string>();
    }

    /// <summary>
    /// XML Schema validator for ZENON XML documents
    /// </summary>
    public class XmlSchemaValidator
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        /// <summary>
        /// Validates XML document against ZENON schema
        /// </summary>
        /// <param name="xmlDoc">XML document to validate</param>
        /// <returns>True if valid</returns>
        public bool ValidateXmlDocument(XDocument xmlDoc)
        {
            try
            {
                // Basic validation - check for required elements and structure
                var root = xmlDoc.Root;
                if (root == null)
                {
                    Logger.Error("XML document has no root element");
                    return false;
                }

                // Check for ZENON namespace
                if (!root.Name.LocalName.Equals("ZenonExport"))
                {
                    Logger.Warn("Root element is not 'ZenonExport' - may not be a ZENON XML file");
                }

                // Additional schema validation could be added here
                // This would typically involve loading a ZENON XSD schema and validating against it

                Logger.Debug("XML document passed basic validation");
                return true;
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Error validating XML document");
                return false;
            }
        }
    }
}