Feature: Convert an XML file to a PDF

  Background:
    Given I am on the start page
    And I select the operation "Convert XML to PDF"

  Scenario: Valid XML
    When I upload "samples/factur-x e-invoice.xml" and run the operation
    Then I see a success toast with the title "XML to PDF Conversion" and the text "PDF generated successfully from factur-x e-invoice.xml ({size}) in {duration}"
    And the API returns the status 200
    And the result status is "valid"
    And the result section "Generated PDF document in base64 encoding" shows the "pdf" from the API
    When I click the download button "Download Invoice PDF"
    Then I see a success toast with the title "Downloaded" and the text "PDF file has been downloaded successfully"
    And the downloaded file "converted-e-invoice-{time}.pdf" has the "pdf" from the API

  Scenario: XML that is not well-formed
    When I upload "malformed.xml" and run the operation
    Then I see a destructive toast with the title "XML to PDF Conversion" and the text "PDF generation failed after {duration}. Mustang CLI could not process the uploaded file. See diagnosticsErrorMessage for details."
    And the API returns the status 400
    And the result status is "invalid"
    And the result has no content section and no download button
    And the diagnostics show the text from the API
