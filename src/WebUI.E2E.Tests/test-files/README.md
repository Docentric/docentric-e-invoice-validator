# Test files for the E2E tests

The feature files use these files and the files in `samples/`. Each file starts one behavior of the web UI that no file in `samples/` starts. All files come from our own samples. Do not add invoices of customers or other companies.

| File | Behavior |
| --- | --- |
| `zugferd-pdfa-warning.pdf` | The invoice is valid, but the PDF/A-3 check fails. The web UI shows a warning. |
| `zugferd-wrong-total.pdf` | The PDF/A-3 check passes, but the embedded invoice has a wrong grand total. |
| `malformed.xml` | XML that is not well-formed. Mustang CLI cannot validate or convert it. |
| `not-a-pdf.pdf` | Text with the extension `.pdf`. The server rejects it before it starts Mustang CLI. |
| `unsupported.txt` | A file type that the web UI rejects. |

Git does not change the line endings of these files (`.gitattributes`).

## Make a file again

A Mustang CLI upgrade can change the result of a file. If a scenario fails after an upgrade, check first if the new result is correct.

- `zugferd-pdfa-warning.pdf`: copy `samples/ZuGFeRD e-Invoice.pdf`. Replace the 4 bytes after `%` in the second line with `aaaa`. PDF/A requires 4 bytes with a value above 127 at this position. Do not change the file length.
- `malformed.xml`: the first half of `samples/factur-x e-invoice.xml`.
- `zugferd-wrong-total.pdf`: change the value of `ram:GrandTotalAmount` in a copy of `samples/factur-x e-invoice.xml` to `99999.99`. Then run this command in the repository root in Git Bash:

  ```bash
  java -Duser.name=e2e-tests -jar src/Server/Mustang-CLI-2.27.0.jar --no-notices --disable-file-logging \
    --action combine --source "samples/ZuGFeRD e-Invoice.pdf" --source-xml <changed XML> \
    --out src/WebUI.E2E.Tests/test-files/zugferd-wrong-total.pdf \
    --format fx --version 2 --profile E --no-additional-attachments -i < /dev/null
  ```

  Mustang CLI writes the user name of the computer into the PDF. `-Duser.name=e2e-tests` prevents this.
