Feature: Page behavior and navigation

  Scenario: The run button needs a file
    Given I am on the start page
    Then I see the heading "Docentric e-Invoice Document Validator"
    And the run button is disabled
    When I select the file "samples/ZuGFeRD e-Invoice.pdf"
    Then the selected file name is "ZuGFeRD e-Invoice.pdf"
    And the run button is enabled

  Scenario: Drag and drop of a file
    Given I am on the start page
    And I select the operation "Validate XML"
    When I drop the file "samples/factur-x e-invoice.xml" on the upload area
    Then the selected file name is "factur-x e-invoice.xml"
    When I run the operation
    Then I see a success toast with the title "XML Validation" and the text "factur-x e-invoice.xml ({size}) is valid. Processed in {duration}"

  Scenario: The run button is disabled during an operation
    Given the API "/api/xml/validate" answers after 2 seconds
    And I am on the start page
    And I select the operation "Validate XML"
    When I upload "samples/factur-x e-invoice.xml" and run the operation
    Then the run button shows "Processing..."
    And the run button is disabled
    And I see a success toast with the title "XML Validation" and the text "factur-x e-invoice.xml ({size}) is valid. Processed in {duration}"
    And the run button shows "Validate XML"
    And the run button is enabled

  Scenario: A different operation removes the result
    Given I am on the start page
    And I select the operation "Validate XML"
    When I upload "samples/factur-x e-invoice.xml" and run the operation
    Then the result status is "valid"
    When I select the operation "Convert XML to PDF"
    Then the page shows no result

  Scenario: Page that does not exist
    Given I open the page "/does-not-exist"
    Then I see the heading "404"
    And I see the text "This page does not exist."
    When I click the link "Go to the start page"
    Then I see the heading "Docentric e-Invoice Document Validator"
