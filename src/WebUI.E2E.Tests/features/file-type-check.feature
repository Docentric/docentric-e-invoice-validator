Feature: File type check in the browser
  The web UI checks the file extension before it sends the file to the API.

  Scenario Outline: File with the wrong type for the operation
    Given I am on the start page
    And I select the operation "<operation>"
    When I upload "<file>" and run the operation
    Then I see a destructive toast with the title "Invalid file type" and the text "<text>"
    And the page shows no result
    And no request goes to the API

    # title-format: <operation> with <file>
    Examples:
      | operation            | file                           | text                                         |
      | Validate PDF         | samples/factur-x e-invoice.xml | Please select a PDF file for this operation  |
      | Extract XML from PDF | samples/factur-x e-invoice.xml | Please select a PDF file for this operation  |
      | Validate XML         | samples/ZuGFeRD e-Invoice.pdf  | Please select an XML file for this operation |
      | Convert XML to PDF   | samples/ZuGFeRD e-Invoice.pdf  | Please select an XML file for this operation |
      | Validate PDF         | unsupported.txt                | Please select a PDF file for this operation  |
