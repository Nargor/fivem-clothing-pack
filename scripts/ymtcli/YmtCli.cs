using System;
using System.IO;
using System.Text;
using System.Xml;
using CodeWalker.GameFiles;

class YmtCli
{
    static int Main(string[] args)
    {
        if (args.Length < 2)
        {
            PrintUsage();
            return 1;
        }

        string cmd = args[0].ToLowerInvariant();
        try
        {
            switch (cmd)
            {
                case "toxml":
                    ToXml(args);
                    return 0;
                case "fromxml":
                    FromXml(args);
                    return 0;
                default:
                    PrintUsage();
                    return 1;
            }
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("ERROR: " + ex);
            return 1;
        }
    }

    static void PrintUsage()
    {
        Console.WriteLine("ymtcli toxml <input.ymt> [output.xml]   - decode a .ymt to readable XML");
        Console.WriteLine("ymtcli fromxml <input.xml> <output.ymt> - encode XML back into a .ymt");
    }

    static void ToXml(string[] args)
    {
        string inPath = args[1];
        string outPath = args.Length > 2 ? args[2] : inPath + ".xml";

        byte[] data = File.ReadAllBytes(inPath);
        YmtFile ymt = new YmtFile();
        ymt.Load(data);

        string filename;
        string xml = MetaXml.GetXml(ymt, out filename);

        File.WriteAllText(outPath, xml, new UTF8Encoding(false));
        Console.WriteLine("Wrote " + outPath);
    }

    static void FromXml(string[] args)
    {
        if (args.Length < 3)
        {
            PrintUsage();
            return;
        }
        string inPath = args[1];
        string outPath = args[2];

        string xml = File.ReadAllText(inPath);
        XmlDocument doc = new XmlDocument();
        doc.LoadXml(xml);

        Meta meta = XmlMeta.GetMeta(doc);
        byte[] built = ResourceBuilder.Build(meta, 2, true);

        File.WriteAllBytes(outPath, built);
        Console.WriteLine("Wrote " + outPath + " (" + built.Length + " bytes)");
    }
}
