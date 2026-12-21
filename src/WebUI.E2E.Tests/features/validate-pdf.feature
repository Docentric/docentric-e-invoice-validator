Feature: Validate a PDF

  Background:
    Given I am on the start page
    And I select the operation "Validate PDF"

  Scenario: Valid PDF
    When I upload "samples/ZuGFeRD e-Invoice.pdf" and run the operation
    Then I see a success toast with the title "PDF Validation" and the text "ZuGFeRD e-Invoice.pdf (69.3 KB) is valid. Processed in {duration}"
    And the API returns the status 200
    And the result status is "valid"
    And the PDF checks show XML invoice valid, PDF/A-3 valid and signature missing
    And the result section "Validation report" shows the "validationReport" from the API
    And the result has no diagnostics
    When I click the download button "Download validation report XML"
    Then I see a success toast with the title "Downloaded" and the text "XML file has been downloaded successfully"
    And the downloaded file "Validation-Report-{time}.xml" has the "validationReport" from the API

  Scenario: Valid PDF with PDF/A-3 warnings
    When I upload "zugferd-pdfa-warning.pdf" and run the operation
    Then I see a warning toast with the title "PDF Validation" and the text "zugferd-pdfa-warning.pdf (69.3 KB) is valid. PDF/A-3 has warnings (BR-FX-DE-03). Processed in {duration}"
    And the API returns the status 200
    And the result status is "valid"
    And the PDF checks show XML invoice valid, PDF/A-3 invalid and signature missing
    And the PDF/A-3 check shows "(warning only - valid under BR-FX-DE-03)"
    And the result section "Validation report" shows the "validationReport" from the API

  Scenario: PDF with errors in the invoice
    When I upload "zugferd-wrong-total.pdf" and run the operation
    Then I see a destructive toast with the title "PDF Validation" and the text "zugferd-wrong-total.pdf (77.7 KB) is invalid. Processed in {duration}"
    And the API returns the status 200
    And the result status is "invalid"
    And the PDF checks show XML invoice invalid, PDF/A-3 valid and signature missing
    And the result section "Validation report" shows the "validationReport" from the API

  Scenario: PDF without an embedded invoice
    When I upload "samples/factur-x e-invoice.pdf" and run the operation
    Then I see a destructive toast with the title "PDF Validation" and the text "Validation failed after {duration}. XML data not found"
    And the API returns the status 400
    And the result status is "invalid"
    And the result section "Validation report" shows the "validationReport" from the API
    And the diagnostics show the text from the API

  Scenario: PDF for which Mustang CLI stops with an exception
    When I upload "src/Server.Tests/TestData/ZuGFeRD e-Invoice with XML validation exception.pdf" and run the operation
    Then I see a destructive toast with the title "PDF Validation" and the text "Validation failed after {duration}. Generic XML validation exception"
    And the API returns the status 400
    And the result status is "invalid"
    And the PDF checks show XML invoice invalid, PDF/A-3 valid and signature missing
    And the diagnostics show the text from the API
    And the page shows no Java stack trace

  Scenario: File with the extension .pdf that is not a PDF
    When I upload "not-a-pdf.pdf" and run the operation
    Then I see a destructive toast with the title "PDF Validation" and the text "Validation failed after {duration}. The uploaded file is not a valid PDF file."
    And the API returns the status 400
    And the result status is "invalid"
    And the result has no content section and no download button
    And the result has no diagnostics
