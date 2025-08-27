using Mono.Addins;

// Declares that this assembly is an add-in
[assembly: Addin("MyZenonAddIn", "1.0")]

// Declares that this add-in depends on the scada v1.0 add-in root
[assembly: AddinDependency("::scada", "1.0")]

[assembly: AddinName("My ZENON AddIn")]
[assembly: AddinDescription("A comprehensive ZENON add-in demonstrating wizard and service functionality for industrial automation")]