$xml = [xml](Get-Content -Path "C:\Users\ADMIN\.nuget\packages\google.genai\1.6.0\lib\net8.0\Google.GenAI.xml")
$xml.doc.members.member | Where-Object { $_.name -like "P:Google.GenAI.Types.Schema*" } | Select-Object -ExpandProperty name
$xml.doc.members.member | Where-Object { $_.name -like "P:Google.GenAI.Types.GenerateContentConfig*" } | Select-Object -ExpandProperty name
