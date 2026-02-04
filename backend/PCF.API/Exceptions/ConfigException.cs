namespace PCF.API.Exceptions;

public class ConfigException(object message) : AppException(message);
public class InternalServerErrorException(object message): AppException(message, 500);

public class NotFoundException(object message) : AppException(message, StatusCodes.Status404NotFound);