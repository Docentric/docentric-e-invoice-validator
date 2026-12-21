Feature: Links

  Scenario: The start page has no link that this feature does not check
    Given I am on the start page
    Then the page has only these links:
      | address                                     |
      | https://www.mustangproject.org/commandline/ |
      | https://github.com/ZUGFeRD/corpus           |
      | api/docs/swagger                            |
      | api/docs/redoc                              |
      | https://mustangproject.org/                 |
      | https://www.mustangproject.org/commandline/ |
      | https://github.com/ZUGFeRD/mustangproject   |
      | https://lovable.dev/                        |

  Scenario Outline: The link "<link>" opens the API documentation
    Given I am on the start page
    Then the link "<link>" opens "<path>" in a new tab with the text "Validates a ZuGFeRD PDF file"

    Examples:
      | link       | path              |
      | Swagger UI | /api/docs/swagger |
      | ReDoc      | /api/docs/redoc   |

  Scenario Outline: The link "<link>" opens a website
    Given I am on the start page
    Then the link "<link>" opens the website "<address>" in a new tab

    Examples:
      | link                                        | address                                     |
      | Mustang-Project CLI                         | https://www.mustangproject.org/commandline/ |
      | View Sample Files on GitHub                 | https://github.com/ZUGFeRD/corpus           |
      | https://mustangproject.org/                 | https://mustangproject.org/                 |
      | https://www.mustangproject.org/commandline/ | https://www.mustangproject.org/commandline/ |
      | https://github.com/ZUGFeRD/mustangproject   | https://github.com/ZUGFeRD/mustangproject   |
      | Lovable platform                            | https://lovable.dev/                        |

  # https://lovable.dev/ is not in this list, because it rejects requests from scripts with the status 403.
  @external
  Scenario Outline: The website <address> exists
    Then the website "<address>" exists

    Examples:
      | address                                     |
      | https://www.mustangproject.org/commandline/ |
      | https://github.com/ZUGFeRD/corpus           |
      | https://mustangproject.org/                 |
      | https://github.com/ZUGFeRD/mustangproject   |
