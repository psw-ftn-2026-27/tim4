open System.Globalization
open System.ComponentModel
let c = CultureInfo.CurrentCulture
printfn "CurrentCulture=%s decimal='%s' group='%s'" c.Name c.NumberFormat.NumberDecimalSeparator c.NumberFormat.NumberGroupSeparator
let conv = TypeDescriptor.GetConverter(typeof<double>)
for v in ["45.25"; "45.2517"; "19.85"; "45,25"] do
  let r = try string (conv.ConvertFrom(null, c, v)) with e -> "GREŠKA: " + e.InnerException.Message
  printfn "%-8s -> %s" v r
