using System.Text;
using Sanzen.VerificaModelli;

// La cartella dei modelli la dà lo script (strumenti/verifica_modelli.ps1) come primo argomento.
Console.OutputEncoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
if (args.Length == 0)
{
    Console.WriteLine("uso: strumenti/verifica_modelli [--correggi] [file…]");
    return VerifierApp.BadUsage;
}

return VerifierApp.Run(args[1..], args[0], Console.Out);
