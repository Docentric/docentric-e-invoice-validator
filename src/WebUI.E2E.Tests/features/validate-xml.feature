Feature: Validate an XML file

  Background:
    Given I am on the start page
    And I select the operation "Validate XML"

  Scenario: Valid XML
    When I upload "samples/factur-x e-invoice.xml" and run the operation
    Then I see a success toast with the title "XML Validation" and the text "factur-x e-invoice.xml ({size}) is valid. Processed in {duration}"
    And the API returns the status 200
    And the result status is "valid"
    And the result section "Validation report" shows the "validationReport" from the API
    And the result has no diagnostics

  Scenario: XML with errors in the invoice
    When I upload "samples/UBL-Invoice-2.0.xml" and run the operation
    Then I see a destructive toast with the title "XML Validation" and the text "UBL-Invoice-2.0.xml ({size}) is invalid. Processed in {duration}"
    And the API returns the status 200
    And the result status is "invalid"
    And the result section "Validation report" shows the "validationReport" from the API

  Scenario: XML that is not well-formed
    When I upload "malformed.xml" and run the operation
    Then I see a destructive toast with the title "XML Validation" and the text "Validation failed after {duration}. File does not appear to be PDF or XML"
    And the API returns the status 400
    And the result status is "invalid"
    And the diagnostics show the text from the API
