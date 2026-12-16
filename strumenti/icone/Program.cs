using System.Text;
using Sanzen.Icone;

// Le cartelle le dà lo script (strumenti/icone.ps1): quella del gioco e quella del foglio da guardare.
Console.OutputEncoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
if (args.Length != 2)
{
    Console.WriteLine("uso: Sanzen.Icone <cartella gioco> <cartella del foglio>");
    return IconsApp.BadUsage;
}

return IconsApp.Run(args[0], args[1], Console.Out);
