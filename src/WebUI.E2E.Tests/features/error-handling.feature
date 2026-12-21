Feature: Server and network errors

  Scenario: The server returns an HTML error page
    Given the API "/api/pdf/validate-zugferd" returns the status 502 with an HTML page
    And I am on the start page
    When I upload "samples/ZuGFeRD e-Invoice.pdf" and run the operation
    Then I see a destructive toast with the title "Operation Failed" and the text "The server returned HTTP 502 without details. (after {duration})"
    And the API returns the status 502
    And the page shows no result
    And the run button is enabled

  Scenario: The server returns JSON that cannot be read
    Given the API "/api/pdf/validate-zugferd" returns incomplete JSON
    And I am on the start page
    When I upload "samples/ZuGFeRD e-Invoice.pdf" and run the operation
    Then I see a destructive toast with the title "Operation Failed" and the text "The server returned HTTP 200 with a response that cannot be read. (after {duration})"
    And the page shows no result

  Scenario: The network connection fails
    Given the API "/api/pdf/validate-zugferd" cannot be reached
    And I am on the start page
    When I upload "samples/ZuGFeRD e-Invoice.pdf" and run the operation
    Then I see a toast with the title "Operation Failed" and the network error of the browser
    And the page shows no result
    And the run button is enabled

  Scenario: The API returns an error code without a message
    Given the API "/api/xml/validate" returns the status 500 with the error code "UnknownError" and no message
    And I am on the start page
    And I select the operation "Validate XML"
    When I upload "samples/factur-x e-invoice.xml" and run the operation
    Then I see a destructive toast with the title "XML Validation" and the text "Validation failed after {duration}. Error code: UnknownError"
    And the API returns the status 500
    And the result status is "invalid"
