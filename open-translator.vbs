' Open Translator launcher:
' 1. Starts the tiny local server hidden (no black window)
' 2. Waits for it to pick a port
' 3. Opens the app in the default browser at http://localhost:<port>
Option Explicit

Dim shell, fso, pf, i, port, url

Set shell = CreateObject("WScript.Shell")
Set fso = CreateObject("Scripting.FileSystemObject")

pf = "E:\Apps\translator\translator-port.txt"

' Remove old port file so we always read a fresh one
If fso.FileExists(pf) Then fso.DeleteFile pf, True

' Start the server hidden (window style 0)
shell.Run "node ""E:\Apps\translator\translator-server.js""", 0, False

' Wait up to 5 seconds for the server to write its port file
i = 0
Do While (Not fso.FileExists(pf)) And i < 50
  WScript.Sleep 100
  i = i + 1
Loop

If fso.FileExists(pf) Then
  port = Trim(fso.OpenTextFile(pf, 1).ReadAll)
  url = "http://localhost:" & port
Else
  url = "http://localhost:8899"
End If

' Open the URL in the default browser
shell.Run "rundll32 url.dll,FileProtocolHandler " & url, 1, False