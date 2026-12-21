Feature: Extract the XML from a PDF

  Background:
    Given I am on the start page
    And I select the operation "Extract XML from PDF"

  Scenario: PDF with an embedded invoice
    When I upload "samples/ZuGFeRD e-Invoice.pdf" and run the operation
    Then I see a success toast with the title "XML Extraction" and the text "XML extracted successfully from ZuGFeRD e-Invoice.pdf (69.3 KB) in {duration}"
    And the API returns the status 200
    And the result status is "valid"
    And the result section "Extracted XML" shows the "xml" from the API
    When I click the download button "Download e-Invoice XML"
    Then I see a success toast with the title "Downloaded" and the text "XML file has been downloaded successfully"
    And the downloaded file "Extracted-e-Invoice-attachment-{time}.xml" has the "xml" from the API

  Scenario: PDF without an embedded invoice
    When I upload "samples/factur-x e-invoice.pdf" and run the operation
    Then I see a destructive toast with the title "XML Extraction" and the text "XML extraction failed after {duration}. The PDF file does not contain an embedded ZUGFeRD or Factur-X XML invoice."
    And the API returns the status 400
    And the result status is "invalid"
    And the result has no content section and no download button
    And the diagnostics show the text from the API
