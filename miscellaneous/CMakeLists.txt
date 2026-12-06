# --------------------------------------------------------
#  Copyright (C) 2004-2026 by EMGU Corporation. All rights reserved.
# --------------------------------------------------------

#IF(HAVE_WINDESKTOP)
#  #MESSAGE(STATUS "MSBUILD_EXECUTABLE_40: ${MSBUILD_EXECUTABLE_40}")
#  IF(NOT ("${MSBUILD_EXECUTABLE_150}" STREQUAL ""))
#    SET(MSBUILD_EXECUTABLE ${MSBUILD_EXECUTABLE_150})
#  ELSE()
#    MESSAGE(STATUS "Not able to find MSBUILD 150, Documentation build may not produce the right output.")
#  ENDIF()
#ENDIF()

IF("${MSBUILD_EXECUTABLE}" STREQUAL "")
  MESSAGE(STATUS "MSBUILD_EXECUTABLE NOT FOUND, skipping documentation projects.")
ELSE()
  IF(HAVE_WINDESKTOP)  
    MESSAGE(STATUS "MSBUILD_EXECUTABLE for documentation building: ${MSBUILD_EXECUTABLE}")
    # The HelpFileFormat (HtmlHelp1 and Website) and OutputPath are set in Emgu.TF.html.shfbproj itself and
    # produce both TF.Help/ (website) and TF.Help/Emgu.TF.Documentation.chm in a single pass. They cannot be
    # overridden with /property:HelpFileFormat=... here: SHFB's BuildHelp MSBuild task loads the project file
    # on its own and silently ignores such global overrides, so no .chm was produced and packaging failed.
    PROJECT(Emgu.TF.Document.Html)
    ADD_CUSTOM_TARGET(
       ${PROJECT_NAME} ALL
       COMMAND ${MSBUILD_EXECUTABLE} /p:Configuration=Release ${CMAKE_CURRENT_SOURCE_DIR}/Emgu.TF.html.shfbproj /property:HelpFileVersion=${CPACK_PACKAGE_VERSION}
       COMMAND zip -r TF.Help.zip TF.Help
       SOURCES ${CMAKE_CURRENT_SOURCE_DIR}/Emgu.TF.html.shfbproj
       WORKING_DIRECTORY ${CMAKE_CURRENT_SOURCE_DIR}/../
    )
    ADD_DEPENDENCIES(${PROJECT_NAME} Emgu.TF Emgu.TF.Protobuf Emgu.TF.Models)

    INSTALL(
      FILES
      "${CMAKE_CURRENT_SOURCE_DIR}/../TF.Help/Emgu.TF.Documentation.chm"
      DESTINATION .
      COMPONENT emgutf_document
      )
  ENDIF()
ENDIF()

